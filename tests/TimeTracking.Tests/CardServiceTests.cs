using Moq;
using TimeTracking.Api.Configuration;
using TimeTracking.Api.Infrastructure.Contracts;
using TimeTracking.Api.Models;
using TimeTracking.Api.Models.Exceptions;
using TimeTracking.Api.Repositories.Contracts;
using TimeTracking.Api.Requests;
using TimeTracking.Api.Services;

namespace TimeTracking.Tests;

public class CardServiceTests
{
    [Fact]
    public async Task TouchAsync_creates_check_in_then_check_out_and_enqueues_outbox_messages()
    {
        var cardRepository = new Mock<ICardRepository>(MockBehavior.Strict);
        var attendanceRepository = new Mock<IAttendanceRepository>(MockBehavior.Strict);
        var outboxWriter = new Mock<IOutboxMessageRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var clock = new Mock<IAppClock>(MockBehavior.Strict);
        var records = new List<AttendanceRecord>();

        cardRepository
            .Setup(repository => repository.GetByUidAsync("card-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EmployeeCard { UserId = 42, CardUid = "card-1" });
        attendanceRepository
            .Setup(repository => repository.GetOpenRecordAsync(42, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => records.FirstOrDefault(record => record.CheckOutAt is null));
        attendanceRepository
            .Setup(repository => repository.HasClosedRecordAsync(42, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => records.Any(record => record.CheckOutAt is not null));
        attendanceRepository
            .Setup(repository => repository.AddAsync(It.IsAny<AttendanceRecord>(), It.IsAny<CancellationToken>()))
            .Callback<AttendanceRecord, CancellationToken>((record, _) => records.Add(record))
            .Returns(Task.CompletedTask);
        attendanceRepository
            .Setup(repository => repository.UpdateAsync(It.IsAny<AttendanceRecord>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        outboxWriter
            .Setup(writer => writer.AddAsync(
                It.Is<IntegrationEvent>(integrationEvent => integrationEvent.EventType == "card.touched"),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        unitOfWork
            .Setup(work => work.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        clock
            .SetupSequence(current => current.UtcNow)
            .Returns(new DateTimeOffset(2026, 6, 1, 9, 0, 0, TimeSpan.Zero))
            .Returns(new DateTimeOffset(2026, 6, 1, 17, 5, 0, TimeSpan.Zero));

        var service = CreateService(
            cardRepository.Object,
            attendanceRepository.Object,
            outboxWriter.Object,
            unitOfWork.Object,
            clock.Object);

        var checkIn = await service.TouchAsync(new CardTouchRequest { CardUid = "card-1" }, CancellationToken.None);
        var checkOut = await service.TouchAsync(new CardTouchRequest { CardUid = "card-1" }, CancellationToken.None);

        Assert.Equal("check_in", checkIn.Action);
        Assert.Equal("check_out", checkOut.Action);
        Assert.Equal(42, checkOut.UserId);
        Assert.NotNull(checkOut.CheckOutAt);
        Assert.Single(records);
        attendanceRepository.Verify(
            repository => repository.AddAsync(It.IsAny<AttendanceRecord>(), It.IsAny<CancellationToken>()),
            Times.Once);
        attendanceRepository.Verify(
            repository => repository.UpdateAsync(It.IsAny<AttendanceRecord>(), It.IsAny<CancellationToken>()),
            Times.Once);
        outboxWriter.Verify(
            writer => writer.AddAsync(It.IsAny<IntegrationEvent>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        unitOfWork.Verify(
            work => work.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task TouchAsync_rejects_third_touch_when_multiple_sessions_are_disabled()
    {
        var cardRepository = new Mock<ICardRepository>(MockBehavior.Strict);
        var attendanceRepository = new Mock<IAttendanceRepository>(MockBehavior.Strict);
        var outboxWriter = new Mock<IOutboxMessageRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var clock = new Mock<IAppClock>(MockBehavior.Strict);
        var records = new List<AttendanceRecord>();

        cardRepository
            .Setup(repository => repository.GetByUidAsync("card-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EmployeeCard { UserId = 42, CardUid = "card-1" });
        attendanceRepository
            .Setup(repository => repository.GetOpenRecordAsync(42, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => records.FirstOrDefault(record => record.CheckOutAt is null));
        attendanceRepository
            .Setup(repository => repository.HasClosedRecordAsync(42, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => records.Any(record => record.CheckOutAt is not null));
        attendanceRepository
            .Setup(repository => repository.AddAsync(It.IsAny<AttendanceRecord>(), It.IsAny<CancellationToken>()))
            .Callback<AttendanceRecord, CancellationToken>((record, _) => records.Add(record))
            .Returns(Task.CompletedTask);
        attendanceRepository
            .Setup(repository => repository.UpdateAsync(It.IsAny<AttendanceRecord>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        outboxWriter
            .Setup(writer => writer.AddAsync(It.IsAny<IntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        unitOfWork
            .Setup(work => work.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        clock
            .SetupSequence(current => current.UtcNow)
            .Returns(new DateTimeOffset(2026, 6, 1, 9, 0, 0, TimeSpan.Zero))
            .Returns(new DateTimeOffset(2026, 6, 1, 17, 0, 0, TimeSpan.Zero))
            .Returns(new DateTimeOffset(2026, 6, 1, 17, 1, 0, TimeSpan.Zero));

        var service = CreateService(
            cardRepository.Object,
            attendanceRepository.Object,
            outboxWriter.Object,
            unitOfWork.Object,
            clock.Object);

        await service.TouchAsync(new CardTouchRequest { CardUid = "card-1" }, CancellationToken.None);
        await service.TouchAsync(new CardTouchRequest { CardUid = "card-1" }, CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.TouchAsync(new CardTouchRequest { CardUid = "card-1" }, CancellationToken.None));
    }

    [Fact]
    public async Task TouchAsync_requires_assigned_card()
    {
        var cardRepository = new Mock<ICardRepository>(MockBehavior.Strict);
        var attendanceRepository = new Mock<IAttendanceRepository>(MockBehavior.Strict);
        var outboxWriter = new Mock<IOutboxMessageRepository>(MockBehavior.Strict);
        var unitOfWork = new Mock<IUnitOfWork>(MockBehavior.Strict);
        var clock = new Mock<IAppClock>(MockBehavior.Strict);

        cardRepository
            .Setup(repository => repository.GetByUidAsync("missing", It.IsAny<CancellationToken>()))
            .ReturnsAsync((EmployeeCard?)null);

        var service = CreateService(
            cardRepository.Object,
            attendanceRepository.Object,
            outboxWriter.Object,
            unitOfWork.Object,
            clock.Object);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.TouchAsync(new CardTouchRequest { CardUid = "missing" }, CancellationToken.None));
    }

    private static CardService CreateService(
        ICardRepository cards,
        IAttendanceRepository attendance,
        IOutboxMessageRepository outboxRepository,
        IUnitOfWork unitOfWork,
        IAppClock appClock) =>
        new(
            cards,
            attendance,
            outboxRepository,
            unitOfWork,
            appClock,
            new TimeTrackingOptions { TimeZoneId = "UTC" });
}
