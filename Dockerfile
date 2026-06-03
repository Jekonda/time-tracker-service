FROM mcr.microsoft.com/dotnet/sdk:8.0 AS restore
WORKDIR /src

COPY TimeTracking.sln ./
COPY src/TimeTracking.EntityFramework/TimeTracking.EntityFramework.csproj src/TimeTracking.EntityFramework/
COPY src/TimeTracking.Api/TimeTracking.Api.csproj src/TimeTracking.Api/
COPY tests/TimeTracking.Tests/TimeTracking.Tests.csproj tests/TimeTracking.Tests/
RUN dotnet restore TimeTracking.sln

FROM restore AS build
COPY . .
RUN dotnet publish src/TimeTracking.Api/TimeTracking.Api.csproj -c Release -o /app/publish --no-restore

FROM build AS testrunner
ENTRYPOINT ["dotnet", "test", "tests/TimeTracking.Tests/TimeTracking.Tests.csproj", "--no-restore", "--verbosity", "normal"]

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "TimeTracking.Api.dll"]
