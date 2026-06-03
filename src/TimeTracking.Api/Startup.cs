using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using TimeTracking.Api.Configuration;
using TimeTracking.Api.Infrastructure.Contracts;
using TimeTracking.Api.Infrastructure.System;
using TimeTracking.Api.Models;
using TimeTracking.Api.Models.Exceptions;
using TimeTracking.Api.Services;
using TimeTracking.Api.Services.Contracts;
using TimeTracking.EntityFramework.Persistence;
using IMessageProducer = TimeTracking.Api.Services.Contracts.IMessageProducer;

namespace TimeTracking.Api;

public class Startup
{
    private readonly IConfiguration _configuration;

    public Startup(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public void ConfigureServices(IServiceCollection services)
    {
        services
            .AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
                options.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
            });

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "TimeTracking API",
                Version = "v1"
            });
        });

        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.SuppressMapClientErrors = false;
        });

        services.Configure<TimeTrackingOptions>(_configuration.GetSection("TimeTracking"));
        services.AddSingleton(provider =>
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<TimeTrackingOptions>>().Value);

        services.Configure<RabbitMqOptions>(_configuration.GetSection("RabbitMq"));
        services.Configure<OutboxDispatcherOptions>(_configuration.GetSection("Outbox"));

        var postgresConnectionString = _configuration.GetConnectionString("Postgres")
            ?? _configuration["Postgres:ConnectionString"]
            ?? throw new InvalidOperationException("PostgreSQL connection string is not configured.");

        services.AddTimeTrackingEntityFramework(postgresConnectionString);
        services.AddSingleton<IAppClock, SystemAppClock>();
        services.AddScoped<IMessageProducer, RabbitMqMessageProducer>();
        services.AddScoped<ICardService, CardService>();
        services.AddScoped<IWorkTimeService, WorkTimeService>();
        services.AddHostedService<OutboxBackgroundService>();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment environment)
    {
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
                var (statusCode, errorCode, message) = exception switch
                {
                    ValidationException validation => (StatusCodes.Status400BadRequest, validation.ErrorCode, validation.Message),
                    NotFoundException notFound => (StatusCodes.Status404NotFound, notFound.ErrorCode, notFound.Message),
                    ConflictException conflict => (StatusCodes.Status409Conflict, conflict.ErrorCode, conflict.Message),
                    BadHttpRequestException badRequest => (StatusCodes.Status400BadRequest, "bad_request", badRequest.Message),
                    DbUpdateException => (StatusCodes.Status409Conflict, "database_error", "The request conflicts with stored data."),
                    _ => (StatusCodes.Status500InternalServerError, "internal_error", "Unexpected service error.")
                };

                context.Response.StatusCode = statusCode;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new ApiError(errorCode, message));
            });
        });

        if (_configuration.GetValue("Database:MigrateOnStartup", true))
        {
            using var scope = app.ApplicationServices.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<TimeTrackingDbContext>();
            dbContext.Database.Migrate();
        }

        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "TimeTracking API v1");
            options.RoutePrefix = "swagger";
        });

        app.UseRouting();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
}
