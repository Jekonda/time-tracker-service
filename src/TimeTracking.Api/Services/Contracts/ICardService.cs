using TimeTracking.Api.Models;
using TimeTracking.Api.Requests;
using TimeTracking.Api.Responses;

namespace TimeTracking.Api.Services.Contracts;

public interface ICardService
{
    Task<CardTouchResponse> TouchAsync(CardTouchRequest request, CancellationToken cancellationToken);

    Task<CardResponse> AssignAsync(CardAssignRequest request, CancellationToken cancellationToken);

    Task<CardResponse> DeleteAsync(CardDeleteRequest request, CancellationToken cancellationToken);

    Task<CardListByUserResponse> ListByUserAsync(UserRequest request, CancellationToken cancellationToken);

    Task<CardListByUserResponse> DeleteAllByUserAsync(UserRequest request, CancellationToken cancellationToken);
}