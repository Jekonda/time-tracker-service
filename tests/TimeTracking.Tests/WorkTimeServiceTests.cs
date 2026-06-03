using Moq;
using TimeTracking.Api.Configuration;
using TimeTracking.Api.Enums;
using TimeTracking.Api.Infrastructure.Contracts;
using TimeTracking.Api.Models;
using TimeTracking.Api.Models.Exceptions;
using TimeTracking.Api.Repositories.Contracts;
using TimeTracking.Api.Requests;
using TimeTracking.Api.Services;

namespace TimeTracking.Tests;

public class WorkTimeServiceTests
{
    [Fact]
    public async Task SetScheduleAsync_validates_days()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.SetScheduleAsync(
                new WorkScheduleSetRequest
                {
                    UserId = 1,
                    StartTime = "09:00",
                    EndTime = "17:00",
                    Days = [0],
                    FreeSchedule = false
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task SetScheduleAsync_enqueues_outbox_message_and_commits()
    {
        var schedules = new Mock<IWorkScheduleRepository>(MockBehavior.Strict);
        var outboxWriter = new Mock<IOutboxMessageRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var savedSchedule = new WorkSchedule
        {
            UserId = 7,
            StartTime = TimeOnly.Parse("09:00"),
            EndTime = TimeOnly.Parse("17:00"),
            Days = [DayOfWeek.Monday],
            FreeSchedule = false,
            UpdatedAt = new DateTimeOffset(2026, 6, 1, 9, 0, 0, TimeSpan.Zero)
        };

        schedules
            .Setup(repository => repository.UpsertAsync(It.IsAny<WorkSchedule>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedSchedule);
        outboxWriter
            .Setup(writer => writer.AddAsync(
                It.Is<IntegrationEvent>(integrationEvent => integrationEvent.EventType == "work_time.schedule_set"),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        unitOfWork
            .Setup(work => work.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var service = CreateService(schedules: schedules.Object, outboxWriter: outboxWriter.Object, unitOfWork: unitOfWork.Object);

        var result = await service.SetScheduleAsync(
            new WorkScheduleSetRequest
            {
                UserId = 7,
                StartTime = "09:00",
                EndTime = "17:00",
                Days = [1],
                FreeSchedule = false
            },
            CancellationToken.None);

        Assert.Equal(7, result.UserId);
        outboxWriter.Verify(writer => writer.AddAsync(It.IsAny<IntegrationEvent>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(work => work.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StatisticsByUserAsync_calculates_worked_missing_and_reasoned_counters()
    {
        var schedule = new WorkSchedule
        {
            UserId = 7,
            StartTime = TimeOnly.Parse("09:00"),
            EndTime = TimeOnly.Parse("17:00"),
            Days = [DayOfWeek.Monday, DayOfWeek.Tuesday],
            FreeSchedule = false,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        var records = new List<AttendanceRecord>
        {
            new()
            {
                UserId = 7,
                CardUid = "card-7",
                WorkDate = new DateOnly(2026, 6, 1),
                CheckInAt = new DateTimeOffset(2026, 6, 1, 9, 15, 0, TimeSpan.Zero),
                CheckOutAt = new DateTimeOffset(2026, 6, 1, 16, 30, 0, TimeSpan.Zero),
                CreatedAt = new DateTimeOffset(2026, 6, 1, 9, 15, 0, TimeSpan.Zero),
                UpdatedAt = new DateTimeOffset(2026, 6, 1, 16, 30, 0, TimeSpan.Zero)
            }
        };
        var userExclusions = new List<WorkExclusion>
        {
            new()
            {
                UserId = 7,
                Type = ExclusionType.FullDay,
                StartAt = new DateTimeOffset(2026, 6, 2, 0, 0, 0, TimeSpan.Zero),
                EndAt = new DateTimeOffset(2026, 6, 3, 0, 0, 0, TimeSpan.Zero),
                CreatedAt = DateTimeOffset.UtcNow
            },
            new()
            {
                UserId = 7,
                Type = ExclusionType.EarlyDeparture,
                StartAt = new DateTimeOffset(2026, 6, 1, 16, 0, 0, TimeSpan.Zero),
                EndAt = new DateTimeOffset(2026, 6, 1, 17, 0, 0, TimeSpan.Zero),
                CreatedAt = DateTimeOffset.UtcNow
            }
        };
        var schedules = new Mock<IWorkScheduleRepository>(MockBehavior.Strict);
        var attendance = new Mock<IAttendanceRepository>(MockBehavior.Strict);
        var exclusions = new Mock<IWorkExclusionRepository>(MockBehavior.Strict);

        schedules
            .Setup(repository => repository.GetByUserAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(schedule);
        attendance
            .Setup(repository => repository.GetByUserAsync(
                7,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);
        exclusions
            .Setup(repository => repository.GetByUsersAsync(
                It.Is<IReadOnlyCollection<long>>(userIds => userIds.SequenceEqual(new[] { 7L })),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(userExclusions);

        var service = CreateService(schedules.Object, attendance.Object, exclusions.Object);

        var result = await service.StatisticsByUserAsync(
            new StatisticsByUserRequest
            {
                UserId = 7,
                Period = null,
                From = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero),
                To = new DateTimeOffset(2026, 6, 3, 0, 0, 0, TimeSpan.Zero)
            },
            CancellationToken.None);

        Assert.Equal(480, result.ExpectedWorkMinutes);
        Assert.Equal(435, result.WorkedMinutes);
        Assert.Equal(45, result.MissingWorkMinutes);
        Assert.Equal(1, result.LateWithoutReason);
        Assert.Equal(0, result.LateWithReason);
        Assert.Equal(0, result.EarlyDepartureWithoutReason);
        Assert.Equal(1, result.EarlyDepartureWithReason);
    }

    private static WorkTimeService CreateService(
        IWorkScheduleRepository? schedules = null,
        IAttendanceRepository? attendance = null,
        IWorkExclusionRepository? exclusions = null,
        IOutboxMessageRepository? outboxWriter = null,
        IUnitOfWork? unitOfWork = null)
    {
        var clock = new Mock<IAppClock>();
        clock.Setup(current => current.UtcNow)
            .Returns(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));

        return new WorkTimeService(
            schedules ?? Mock.Of<IWorkScheduleRepository>(),
            exclusions ?? Mock.Of<IWorkExclusionRepository>(),
            attendance ?? Mock.Of<IAttendanceRepository>(),
            outboxWriter ?? Mock.Of<IOutboxMessageRepository>(),
            unitOfWork ?? Mock.Of<IUnitOfWork>(),
            clock.Object,
            new TimeTrackingOptions { TimeZoneId = "UTC", MaxLimit = 500, DefaultStatisticsPeriod = "month" });
    }
}
