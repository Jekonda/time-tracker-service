using TimeTracking.Api.Configuration;
using TimeTracking.Api.Infrastructure.Contracts;
using TimeTracking.Api.Models;
using TimeTracking.Api.Models.Exceptions;
using TimeTracking.Api.Repositories.Contracts;
using TimeTracking.Api.Requests;
using TimeTracking.Api.Responses;
using TimeTracking.Api.Services.Contracts;

namespace TimeTracking.Api.Services;

public class CardService : ICardService
{
    private readonly ICardRepository _cardRepository;
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IOutboxMessageRepository _outboxMessageRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAppClock _appClock;
    private readonly TimeTrackingOptions _options;

    public CardService(
        ICardRepository cardRepository,
        IAttendanceRepository attendanceRepository,
        IOutboxMessageRepository outboxMessageRepository,
        IUnitOfWork unitOfWork,
        IAppClock appClock,
        TimeTrackingOptions options)
    {
        _cardRepository = cardRepository;
        _attendanceRepository = attendanceRepository;
        _outboxMessageRepository = outboxMessageRepository;
        _unitOfWork = unitOfWork;
        _appClock = appClock;
        _options = options;
    }

    public async Task<CardTouchResponse> TouchAsync(CardTouchRequest request, CancellationToken cancellationToken)
    {
        var cardUid = RequiredCardUid(request.CardUid);
        var card = await _cardRepository.GetByUidAsync(cardUid, cancellationToken)
            ?? throw new NotFoundException($"Card '{cardUid}' is not assigned to a user.");

        var now = _appClock.UtcNow.ToUniversalTime();
        var workDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, ResolveTimeZone()).DateTime);
        var openRecord = await _attendanceRepository.GetOpenRecordAsync(card.UserId, workDate, cancellationToken);

        AttendanceRecord record;
        string action;

        if (openRecord is null)
        {
            if (!_options.AllowMultipleSessionsPerDay &&
                await _attendanceRepository.HasClosedRecordAsync(card.UserId, workDate, cancellationToken))
            {
                throw new ConflictException("Work day is already closed for this user.");
            }

            record = new AttendanceRecord
            {
                UserId = card.UserId,
                CardUid = cardUid,
                WorkDate = workDate,
                CheckInAt = now,
                CreatedAt = now,
                UpdatedAt = now
            };

            await _attendanceRepository.AddAsync(record, cancellationToken);
            action = "check_in";
        }
        else
        {
            openRecord.CheckOutAt = now;
            openRecord.UpdatedAt = now;
            await _attendanceRepository.UpdateAsync(openRecord, cancellationToken);
            record = openRecord;
            action = "check_out";
        }

        await _outboxMessageRepository.AddAsync(
            new IntegrationEvent
            {
                EventType = "card.touched",
                OccurredAt = now,
                Payload = new
                {
                    card_uid = cardUid,
                    user_id = card.UserId,
                    action,
                    work_date = workDate,
                    touched_at = now
                }
            },
            cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return new CardTouchResponse
        {
            CardUid = cardUid,
            UserId = card.UserId,
            Action = action,
            CheckInAt = record.CheckInAt,
            CheckOutAt = record.CheckOutAt
        };
    }

    public async Task<CardResponse> AssignAsync(CardAssignRequest request, CancellationToken cancellationToken)
    {
        var userId = RequiredUserId(request.UserId);
        var cardUid = RequiredCardUid(request.CardUid);
        var now = _appClock.UtcNow.ToUniversalTime();
        var card = await _cardRepository.UpsertAsync(userId, cardUid, now, cancellationToken);

        await _outboxMessageRepository.AddAsync(
            new IntegrationEvent
            {
                EventType = "card.assigned",
                OccurredAt = now,
                Payload = new { card_uid = card.CardUid, user_id = card.UserId }
            },
            cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return new CardResponse { CardUid = card.CardUid, UserId = card.UserId };
    }

    public async Task<CardResponse> DeleteAsync(CardDeleteRequest request, CancellationToken cancellationToken)
    {
        var cardUid = RequiredCardUid(request.CardUid);
        var card = await _cardRepository.DeleteByUidAsync(cardUid, cancellationToken)
            ?? throw new NotFoundException($"Card '{cardUid}' was not found.");
        var now = _appClock.UtcNow.ToUniversalTime();

        await _outboxMessageRepository.AddAsync(
            new IntegrationEvent
            {
                EventType = "card.deleted",
                OccurredAt = now,
                Payload = new { card_uid = card.CardUid, user_id = card.UserId }
            },
            cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return new CardResponse { CardUid = card.CardUid, UserId = card.UserId };
    }

    public async Task<CardListByUserResponse> ListByUserAsync(UserRequest request, CancellationToken cancellationToken)
    {
        var userId = RequiredUserId(request.UserId);
        var userCards = await _cardRepository.ListByUserAsync(userId, cancellationToken);
        return new CardListByUserResponse
        {
            UserId = userId,
            CardUids = userCards.Select(card => card.CardUid).Order(StringComparer.Ordinal).ToArray()
        };
    }

    public async Task<CardListByUserResponse> DeleteAllByUserAsync(UserRequest request, CancellationToken cancellationToken)
    {
        var userId = RequiredUserId(request.UserId);
        var deletedCards = await _cardRepository.DeleteAllByUserAsync(userId, cancellationToken);
        var cardUids = deletedCards.Select(card => card.CardUid).Order(StringComparer.Ordinal).ToArray();

        await _outboxMessageRepository.AddAsync(
            new IntegrationEvent
            {
                EventType = "card.deleted_all_by_user",
                OccurredAt = _appClock.UtcNow.ToUniversalTime(),
                Payload = new { user_id = userId, card_uids = cardUids }
            },
            cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return new CardListByUserResponse { UserId = userId, CardUids = cardUids };
    }

    private TimeZoneInfo ResolveTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(_options.TimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            throw new ValidationException($"Configured time zone '{_options.TimeZoneId}' was not found.");
        }
        catch (InvalidTimeZoneException)
        {
            throw new ValidationException($"Configured time zone '{_options.TimeZoneId}' is invalid.");
        }
    }

    internal static string RequiredCardUid(string? cardUid)
    {
        if (string.IsNullOrWhiteSpace(cardUid))
        {
            throw new ValidationException("'card_uid' is required.");
        }

        return cardUid.Trim();
    }

    internal static long RequiredUserId(long? userId)
    {
        if (userId is null or <= 0)
        {
            throw new ValidationException("'user_id' must be greater than zero.");
        }

        return userId.Value;
    }
}
