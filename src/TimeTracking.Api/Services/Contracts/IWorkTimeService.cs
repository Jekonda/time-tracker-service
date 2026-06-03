using TimeTracking.Api.Models;
using TimeTracking.Api.Requests;
using TimeTracking.Api.Responses;

namespace TimeTracking.Api.Services.Contracts;

public interface IWorkTimeService
{
    Task<WorkScheduleResponse> SetScheduleAsync(WorkScheduleSetRequest request, CancellationToken cancellationToken);

    Task<WorkScheduleResponse> GetScheduleAsync(UserRequest request, CancellationToken cancellationToken);

    Task<WorkExclusionResponse> AddExclusionAsync(WorkExclusionAddRequest request, CancellationToken cancellationToken);

    Task<WorkExclusionListResponse> GetExclusionsAsync(UserRequest request, CancellationToken cancellationToken);

    Task<HistoryResponse> HistoryByUserAsync(HistoryByUserRequest request, CancellationToken cancellationToken);

    Task<HistoryResponse> HistoryAsync(HistoryRequest request, CancellationToken cancellationToken);

    Task<UserStatisticsResponse> StatisticsByUserAsync(StatisticsByUserRequest request,
        CancellationToken cancellationToken);

    Task<StatisticsResponse> StatisticsAsync(StatisticsRequest request, CancellationToken cancellationToken);
}