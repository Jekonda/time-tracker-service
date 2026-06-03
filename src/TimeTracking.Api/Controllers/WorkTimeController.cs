using Microsoft.AspNetCore.Mvc;
using TimeTracking.Api.Models;
using TimeTracking.Api.Requests;
using TimeTracking.Api.Responses;
using TimeTracking.Api.Services.Contracts;

namespace TimeTracking.Api.Controllers;

[ApiController]
[Route("work_time")]
[Consumes("application/json")]
[Produces("application/json")]
public class WorkTimeController : ControllerBase
{
    private readonly IWorkTimeService _workTimeService;

    public WorkTimeController(IWorkTimeService workTimeService)
    {
        _workTimeService = workTimeService;
    }

    [HttpPost("set")]
    public async Task<IActionResult> Set(WorkScheduleSetApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _workTimeService.SetScheduleAsync(
            new WorkScheduleSetRequest
            {
                UserId = request.UserId,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Days = request.Days,
                FreeSchedule = request.FreeSchedule
            },
            cancellationToken);
        return Ok(ToApiResponse(response));
    }

    [HttpPost("get")]
    public async Task<IActionResult> Get(UserApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _workTimeService.GetScheduleAsync(
            new UserRequest { UserId = request.UserId },
            cancellationToken);

        return Ok(ToApiResponse(response));
    }

    [HttpPost("add_exclusion")]
    public async Task<IActionResult> AddExclusion(WorkExclusionAddApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _workTimeService.AddExclusionAsync(
            new WorkExclusionAddRequest
            {
                UserId = request.UserId,
                TypeExclusion = request.TypeExclusion,
                StartDatetime = request.StartDatetime,
                EndDatetime = request.EndDatetime
            },
            cancellationToken);
        return Ok(ToApiResponse(response));
    }

    [HttpPost("get_exclusion")]
    public async Task<IActionResult> GetExclusion(UserApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _workTimeService.GetExclusionsAsync(
            new UserRequest { UserId = request.UserId },
            cancellationToken);

        return Ok(
            new WorkExclusionListApiResponse
            {
                UserId = response.UserId,
                Exclusions = response.Exclusions.Select(ToApiResponse).ToArray()
            });
    }

    [HttpPost("history_by_user")]
    public async Task<IActionResult> HistoryByUser(HistoryByUserApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _workTimeService.HistoryByUserAsync(
            new HistoryByUserRequest
            {
                UserId = request.UserId,
                Period = request.Period,
                From = request.From,
                To = request.To,
                Limit = request.Limit
            },
            cancellationToken);
        return Ok(ToApiResponse(response));
    }

    [HttpPost("history")]
    public async Task<IActionResult> History(HistoryApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _workTimeService.HistoryAsync(
            new HistoryRequest
            {
                Limit = request.Limit,
                Period = request.Period,
                From = request.From,
                To = request.To
            },
            cancellationToken);
        return Ok(ToApiResponse(response));
    }

    [HttpPost("statistics_by_user")]
    public async Task<IActionResult> StatisticsByUser(StatisticsByUserApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _workTimeService.StatisticsByUserAsync(
            new StatisticsByUserRequest
            {
                UserId = request.UserId,
                Period = request.Period,
                From = request.From,
                To = request.To
            },
            cancellationToken);
        return Ok(ToApiResponse(response));
    }

    [HttpPost("statistics")]
    public async Task<IActionResult> Statistics(StatisticsApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _workTimeService.StatisticsAsync(
            new StatisticsRequest
            {
                Limit = request.Limit,
                Period = request.Period,
                From = request.From,
                To = request.To
            },
            cancellationToken);
        return Ok(ToApiResponse(response));
    }

    private static WorkScheduleApiResponse ToApiResponse(WorkScheduleResponse response) =>
        new()
        {
            UserId = response.UserId,
            StartTime = response.StartTime,
            EndTime = response.EndTime,
            Days = response.Days,
            FreeSchedule = response.FreeSchedule
        };

    private static WorkExclusionApiResponse ToApiResponse(WorkExclusionResponse response) =>
        new()
        {
            UserId = response.UserId,
            TypeExclusion = response.TypeExclusion,
            StartDatetime = response.StartDatetime,
            EndDatetime = response.EndDatetime
        };

    private static HistoryApiResponse ToApiResponse(HistoryResponse response) =>
        new()
        {
            From = response.From,
            To = response.To,
            Items = response.Items.Select(ToApiResponse).ToArray()
        };

    private static HistoryItemApiResponse ToApiResponse(HistoryItemResponse response) =>
        new()
        {
            UserId = response.UserId,
            CardUid = response.CardUid,
            WorkDate = response.WorkDate,
            CheckInAt = response.CheckInAt,
            CheckOutAt = response.CheckOutAt,
            WorkedMinutes = response.WorkedMinutes
        };

    private static UserStatisticsApiResponse ToApiResponse(UserStatisticsResponse response) =>
        new()
        {
            UserId = response.UserId,
            ExpectedWorkMinutes = response.ExpectedWorkMinutes,
            WorkedMinutes = response.WorkedMinutes,
            MissingWorkMinutes = response.MissingWorkMinutes,
            LateWithoutReason = response.LateWithoutReason,
            LateWithReason = response.LateWithReason,
            EarlyDepartureWithoutReason = response.EarlyDepartureWithoutReason,
            EarlyDepartureWithReason = response.EarlyDepartureWithReason
        };

    private static StatisticsApiResponse ToApiResponse(StatisticsResponse response) =>
        new()
        {
            From = response.From,
            To = response.To,
            Items = response.Items.Select(ToApiResponse).ToArray()
        };
}
