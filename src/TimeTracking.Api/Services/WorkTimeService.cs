using TimeTracking.Api.Configuration;
using TimeTracking.Api.Enums;
using TimeTracking.Api.Infrastructure.Contracts;
using TimeTracking.Api.Models;
using TimeTracking.Api.Models.Exceptions;
using TimeTracking.Api.Repositories.Contracts;
using TimeTracking.Api.Requests;
using TimeTracking.Api.Responses;
using TimeTracking.Api.Services.Contracts;

namespace TimeTracking.Api.Services;

public class WorkTimeService : IWorkTimeService
{
    private readonly IWorkScheduleRepository _schedulesRepository;
    private readonly IWorkExclusionRepository _exclusionsRepository;
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IOutboxMessageRepository _outboxMessageRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAppClock _appClock;
    private readonly TimeTrackingOptions _options;

    public WorkTimeService(
        IWorkScheduleRepository schedulesRepository,
        IWorkExclusionRepository exclusionsRepository,
        IAttendanceRepository attendanceRepository,
        IOutboxMessageRepository outboxMessageRepository,
        IUnitOfWork unitOfWork,
        IAppClock appClock,
        TimeTrackingOptions options)
    {
        _schedulesRepository = schedulesRepository;
        _exclusionsRepository = exclusionsRepository;
        _attendanceRepository = attendanceRepository;
        _outboxMessageRepository = outboxMessageRepository;
        _unitOfWork = unitOfWork;
        _appClock = appClock;
        _options = options;
    }

    public async Task<WorkScheduleResponse> SetScheduleAsync(WorkScheduleSetRequest request, CancellationToken cancellationToken)
    {
        var userId = CardService.RequiredUserId(request.UserId);
        var startTime = ParseTime(request.StartTime, "start_time");
        var endTime = ParseTime(request.EndTime, "end_time");
        var days = RequiredDays(request.Days);

        if (endTime <= startTime)
        {
            throw new ValidationException("'end_time' must be later than 'start_time'.");
        }

        var schedule = new WorkSchedule
        {
            UserId = userId,
            StartTime = startTime,
            EndTime = endTime,
            Days = days,
            FreeSchedule = request.FreeSchedule ?? false,
            UpdatedAt = _appClock.UtcNow.ToUniversalTime()
        };

        var saved = await _schedulesRepository.UpsertAsync(schedule, cancellationToken);

        await _outboxMessageRepository.AddAsync(
            new IntegrationEvent
            {
                EventType = "work_time.schedule_set",
                OccurredAt = saved.UpdatedAt,
                Payload = new
                {
                    user_id = saved.UserId,
                    start_time = saved.StartTime,
                    end_time = saved.EndTime,
                    days = saved.Days.Select(ToIsoDay).ToArray(),
                    free_schedule = saved.FreeSchedule
                }
            },
            cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return ToScheduleResponse(saved);
    }

    public async Task<WorkScheduleResponse> GetScheduleAsync(UserRequest request, CancellationToken cancellationToken)
    {
        var userId = CardService.RequiredUserId(request.UserId);
        var schedule = await _schedulesRepository.GetByUserAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"Work schedule for user '{userId}' was not found.");

        return ToScheduleResponse(schedule);
    }

    public async Task<WorkExclusionResponse> AddExclusionAsync(WorkExclusionAddRequest request, CancellationToken cancellationToken)
    {
        var userId = CardService.RequiredUserId(request.UserId);
        var type = ParseExclusionType(request.TypeExclusion);
        var startAt = RequiredDateTime(request.StartDatetime, "start_datetime");
        var endAt = RequiredDateTime(request.EndDatetime, "end_datetime");

        if (endAt <= startAt)
        {
            throw new ValidationException("'end_datetime' must be later than 'start_datetime'.");
        }

        var now = _appClock.UtcNow.ToUniversalTime();
        var exclusion = new WorkExclusion
        {
            UserId = userId,
            Type = type,
            StartAt = startAt,
            EndAt = endAt,
            CreatedAt = now
        };

        await _exclusionsRepository.AddAsync(exclusion, cancellationToken);

        await _outboxMessageRepository.AddAsync(
            new IntegrationEvent
            {
                EventType = "work_time.exclusion_added",
                OccurredAt = now,
                Payload = new
                {
                    user_id = userId,
                    type_exclusion = ToWireValue(type),
                    start_datetime = startAt,
                    end_datetime = endAt
                }
            },
            cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);

        return ToExclusionResponse(exclusion);
    }

    public async Task<WorkExclusionListResponse> GetExclusionsAsync(UserRequest request, CancellationToken cancellationToken)
    {
        var userId = CardService.RequiredUserId(request.UserId);
        var userExclusions = await _exclusionsRepository.GetByUserAsync(userId, cancellationToken);
        return new WorkExclusionListResponse
        {
            UserId = userId,
            Exclusions = userExclusions.Select(ToExclusionResponse).ToArray()
        };
    }

    public async Task<HistoryResponse> HistoryByUserAsync(HistoryByUserRequest request, CancellationToken cancellationToken)
    {
        var userId = CardService.RequiredUserId(request.UserId);
        var period = ResolvePeriod(request.Period, request.From, request.To);
        var limit = NormalizeLimit(request.Limit ?? _options.MaxLimit);
        var records = await _attendanceRepository.GetByUserAsync(userId, period.FromUtc, period.ToUtc, limit, cancellationToken);
        return new HistoryResponse
        {
            From = period.FromUtc,
            To = period.ToUtc,
            Items = records.Select(ToHistoryItem).ToArray()
        };
    }

    public async Task<HistoryResponse> HistoryAsync(HistoryRequest request, CancellationToken cancellationToken)
    {
        var limit = NormalizeLimit(request.Limit);
        var period = ResolvePeriod(request.Period, request.From, request.To);
        var records = await _attendanceRepository.GetAllAsync(period.FromUtc, period.ToUtc, limit, cancellationToken);
        return new HistoryResponse
        {
            From = period.FromUtc,
            To = period.ToUtc,
            Items = records.Select(ToHistoryItem).ToArray()
        };
    }

    public async Task<UserStatisticsResponse> StatisticsByUserAsync(StatisticsByUserRequest request, CancellationToken cancellationToken)
    {
        var userId = CardService.RequiredUserId(request.UserId);
        var period = ResolvePeriod(request.Period, request.From, request.To);
        return await BuildUserStatisticsAsync(userId, period, cancellationToken);
    }

    public async Task<StatisticsResponse> StatisticsAsync(StatisticsRequest request, CancellationToken cancellationToken)
    {
        var limit = NormalizeLimit(request.Limit);
        var period = ResolvePeriod(request.Period, request.From, request.To);
        var records = await _attendanceRepository.GetAllAsync(period.FromUtc, period.ToUtc, limit, cancellationToken);
        var userIds = records.Select(record => record.UserId).Distinct().Order().Take(limit).ToArray();

        var items = new List<UserStatisticsResponse>(userIds.Length);
        foreach (var userId in userIds)
        {
            items.Add(await BuildUserStatisticsAsync(userId, period, cancellationToken));
        }

        return new StatisticsResponse
        {
            From = period.FromUtc,
            To = period.ToUtc,
            Items = items
        };
    }

    private async Task<UserStatisticsResponse> BuildUserStatisticsAsync(long userId, PeriodRange period, CancellationToken cancellationToken)
    {
        var schedule = await _schedulesRepository.GetByUserAsync(userId, cancellationToken);
        var records = await _attendanceRepository.GetByUserAsync(userId, period.FromUtc, period.ToUtc, _options.MaxLimit, cancellationToken);
        var userExclusions = await _exclusionsRepository.GetByUsersAsync([userId], period.FromUtc, period.ToUtc, cancellationToken);

        var expected = schedule is null
            ? TimeSpan.Zero
            : CalculateExpectedDuration(schedule, userExclusions, period);
        var worked = records.Aggregate(TimeSpan.Zero, (sum, record) => sum + record.WorkedDuration);
        var counters = schedule is null
            ? AttendanceCounters.Empty
            : CountAttendanceIssues(schedule, records, userExclusions);

        return new UserStatisticsResponse
        {
            UserId = userId,
            ExpectedWorkMinutes = ToMinutes(expected),
            WorkedMinutes = ToMinutes(worked),
            MissingWorkMinutes = ToMinutes(expected > worked ? expected - worked : TimeSpan.Zero),
            LateWithoutReason = counters.LateWithoutReason,
            LateWithReason = counters.LateWithReason,
            EarlyDepartureWithoutReason = counters.EarlyDepartureWithoutReason,
            EarlyDepartureWithReason = counters.EarlyDepartureWithReason
        };
    }

    private TimeSpan CalculateExpectedDuration(WorkSchedule schedule, IReadOnlyCollection<WorkExclusion> userExclusions, PeriodRange period)
    {
        var fromLocal = ToLocalDate(period.FromUtc);
        var toLocal = ToLocalDate(period.ToUtc.AddTicks(-1));
        var expected = TimeSpan.Zero;

        for (var day = fromLocal; day <= toLocal; day = day.AddDays(1))
        {
            if (!schedule.Days.Contains(day.DayOfWeek) || HasFullDayExclusion(userExclusions, day))
            {
                continue;
            }

            expected += schedule.DailyExpectedDuration;
        }

        return expected;
    }

    private AttendanceCounters CountAttendanceIssues(
        WorkSchedule schedule,
        IReadOnlyCollection<AttendanceRecord> records,
        IReadOnlyCollection<WorkExclusion> userExclusions)
    {
        if (schedule.FreeSchedule)
        {
            return AttendanceCounters.Empty;
        }

        var counters = new AttendanceCounters();
        var arrivalGrace = TimeSpan.FromMinutes(Math.Max(0, _options.AllowedArrivalGraceMinutes));
        var departureGrace = TimeSpan.FromMinutes(Math.Max(0, _options.AllowedDepartureGraceMinutes));

        foreach (var record in records.Where(record => record.CheckOutAt is not null))
        {
            var localCheckIn = ToLocalDateTime(record.CheckInAt);
            var localCheckOut = ToLocalDateTime(record.CheckOutAt!.Value);

            if (!schedule.Days.Contains(localCheckIn.DayOfWeek) || HasFullDayExclusion(userExclusions, DateOnly.FromDateTime(localCheckIn)))
            {
                continue;
            }

            if (TimeOnly.FromDateTime(localCheckIn) > schedule.StartTime.Add(arrivalGrace))
            {
                if (HasPointExclusion(userExclusions, ExclusionType.LateArrival, record.CheckInAt))
                {
                    counters.LateWithReason++;
                }
                else
                {
                    counters.LateWithoutReason++;
                }
            }

            if (TimeOnly.FromDateTime(localCheckOut) < schedule.EndTime.Add(-departureGrace))
            {
                if (HasPointExclusion(userExclusions, ExclusionType.EarlyDeparture, record.CheckOutAt.Value))
                {
                    counters.EarlyDepartureWithReason++;
                }
                else
                {
                    counters.EarlyDepartureWithoutReason++;
                }
            }
        }

        return counters;
    }

    private bool HasFullDayExclusion(IReadOnlyCollection<WorkExclusion> userExclusions, DateOnly day) =>
        userExclusions.Any(exclusion =>
            (exclusion.Type is ExclusionType.FullDay or ExclusionType.Vacation or ExclusionType.DayOff) &&
            ToLocalDate(exclusion.StartAt) <= day &&
            ToLocalDate(exclusion.EndAt.AddTicks(-1)) >= day);

    private static bool HasPointExclusion(IReadOnlyCollection<WorkExclusion> userExclusions, ExclusionType type, DateTimeOffset point) =>
        userExclusions.Any(exclusion => exclusion.Type == type && exclusion.StartAt <= point && exclusion.EndAt >= point);

    private PeriodRange ResolvePeriod(PeriodType? period, DateTimeOffset? from, DateTimeOffset? to)
    {
        if (from is not null || to is not null)
        {
            if (from is null || to is null)
            {
                throw new ValidationException("Both 'from' and 'to' must be provided when filtering by explicit dates.");
            }

            var fromUtc = from.Value.ToUniversalTime();
            var toUtc = to.Value.ToUniversalTime();

            if (toUtc <= fromUtc)
            {
                throw new ValidationException("'to' must be later than 'from'.");
            }

            return new PeriodRange { FromUtc = fromUtc, ToUtc = toUtc };
        }

        var nowLocal = TimeZoneInfo.ConvertTime(_appClock.UtcNow.ToUniversalTime(), ResolveTimeZone());
        var normalizedPeriod = period ?? ParseConfiguredDefaultPeriod();

        DateTimeOffset localFrom;
        DateTimeOffset localTo;

        switch (normalizedPeriod)
        {
            case PeriodType.Week:
                var diff = ((int)nowLocal.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
                var weekStart = nowLocal.Date.AddDays(-diff);
                localFrom = new DateTimeOffset(weekStart, nowLocal.Offset);
                localTo = localFrom.AddDays(7);
                break;
            case PeriodType.Month:
                localFrom = new DateTimeOffset(new DateTime(nowLocal.Year, nowLocal.Month, 1), nowLocal.Offset);
                localTo = localFrom.AddMonths(1);
                break;
            case PeriodType.Year:
                localFrom = new DateTimeOffset(new DateTime(nowLocal.Year, 1, 1), nowLocal.Offset);
                localTo = localFrom.AddYears(1);
                break;
            case PeriodType.All:
                localFrom = DateTimeOffset.MinValue.ToUniversalTime();
                localTo = DateTimeOffset.MaxValue.ToUniversalTime();
                return new PeriodRange { FromUtc = localFrom, ToUtc = localTo };
            default:
                throw new ValidationException("'period' must be one of: week, month, year, all.");
        }

        return new PeriodRange { FromUtc = localFrom.ToUniversalTime(), ToUtc = localTo.ToUniversalTime() };
    }

    private PeriodType ParseConfiguredDefaultPeriod()
    {
        return _options.DefaultStatisticsPeriod.Trim().ToLowerInvariant() switch
        {
            "week" => PeriodType.Week,
            "month" => PeriodType.Month,
            "year" => PeriodType.Year,
            "all" => PeriodType.All,
            _ => throw new ValidationException(
                $"Configured default period '{_options.DefaultStatisticsPeriod}' must be one of: week, month, year, all.")
        };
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

    private DateOnly ToLocalDate(DateTimeOffset utcDateTime) => DateOnly.FromDateTime(ToLocalDateTime(utcDateTime));

    private DateTime ToLocalDateTime(DateTimeOffset utcDateTime) =>
        TimeZoneInfo.ConvertTime(utcDateTime.ToUniversalTime(), ResolveTimeZone()).DateTime;

    private int NormalizeLimit(int? limit)
    {
        if (limit is null or <= 0)
        {
            throw new ValidationException("'limit' must be greater than zero.");
        }

        return Math.Min(limit.Value, Math.Max(1, _options.MaxLimit));
    }

    private static TimeOnly ParseTime(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value) || !TimeOnly.TryParse(value, out var result))
        {
            throw new ValidationException($"'{fieldName}' must be a valid time value, for example '09:00'.");
        }

        return result;
    }

    private static List<DayOfWeek> RequiredDays(IReadOnlyCollection<int>? days)
    {
        if (days is null || days.Count == 0)
        {
            throw new ValidationException("'days' must contain at least one ISO day number from 1 to 7.");
        }

        if (days.Any(day => day is < 1 or > 7))
        {
            throw new ValidationException("'days' values must be ISO day numbers from 1 to 7.");
        }

        return days.Select(FromIsoDay).Distinct().Order().ToList();
    }

    private static DateTimeOffset RequiredDateTime(DateTimeOffset? value, string fieldName)
    {
        if (value is null)
        {
            throw new ValidationException($"'{fieldName}' is required.");
        }

        return value.Value.ToUniversalTime();
    }

    private static ExclusionType ParseExclusionType(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationException("'type_exclusion' is required.");
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "late_arrival" or "come_later" or "allowed_late_arrival" => ExclusionType.LateArrival,
            "early_departure" or "leave_early" or "allowed_early_departure" => ExclusionType.EarlyDeparture,
            "full_day" or "full_working_day" => ExclusionType.FullDay,
            "vacation" => ExclusionType.Vacation,
            "day_off" or "weekend" => ExclusionType.DayOff,
            _ => throw new ValidationException("'type_exclusion' must be one of: late_arrival, early_departure, full_day, vacation, day_off.")
        };
    }

    private static DayOfWeek FromIsoDay(int day) => day == 7 ? DayOfWeek.Sunday : (DayOfWeek)day;

    private static int ToIsoDay(DayOfWeek day) => day == DayOfWeek.Sunday ? 7 : (int)day;

    private static string ToWireValue(ExclusionType type) => type switch
    {
        ExclusionType.LateArrival => "late_arrival",
        ExclusionType.EarlyDeparture => "early_departure",
        ExclusionType.FullDay => "full_day",
        ExclusionType.Vacation => "vacation",
        ExclusionType.DayOff => "day_off",
        _ => type.ToString()
    };

    private static WorkScheduleResponse ToScheduleResponse(WorkSchedule schedule) =>
        new()
        {
            UserId = schedule.UserId,
            StartTime = schedule.StartTime.ToString("HH:mm"),
            EndTime = schedule.EndTime.ToString("HH:mm"),
            Days = schedule.Days.Select(ToIsoDay).Order().ToArray(),
            FreeSchedule = schedule.FreeSchedule
        };

    private static WorkExclusionResponse ToExclusionResponse(WorkExclusion exclusion) =>
        new()
        {
            UserId = exclusion.UserId,
            TypeExclusion = ToWireValue(exclusion.Type),
            StartDatetime = exclusion.StartAt,
            EndDatetime = exclusion.EndAt
        };

    private static HistoryItemResponse ToHistoryItem(AttendanceRecord record) =>
        new()
        {
            UserId = record.UserId,
            CardUid = record.CardUid,
            WorkDate = record.WorkDate,
            CheckInAt = record.CheckInAt,
            CheckOutAt = record.CheckOutAt,
            WorkedMinutes = ToMinutes(record.WorkedDuration)
        };

    private static long ToMinutes(TimeSpan duration) => (long)Math.Round(duration.TotalMinutes, MidpointRounding.AwayFromZero);
}
