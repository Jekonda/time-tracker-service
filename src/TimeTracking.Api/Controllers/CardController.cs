using Microsoft.AspNetCore.Mvc;
using TimeTracking.Api.Models;
using TimeTracking.Api.Requests;
using TimeTracking.Api.Responses;
using TimeTracking.Api.Services.Contracts;

namespace TimeTracking.Api.Controllers;

[ApiController]
[Route("card")]
[Consumes("application/json")]
[Produces("application/json")]
public class CardController : ControllerBase
{
    private readonly ICardService _cardService;

    public CardController(ICardService cardService)
    {
        _cardService = cardService;
    }

    [HttpPost("touch")]
    public async Task<IActionResult> Touch(CardTouchApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _cardService.TouchAsync(
            new CardTouchRequest { CardUid = request.CardUid },
            cancellationToken);

        return Ok(
            new CardTouchApiResponse
            {
                CardUid = response.CardUid,
                UserId = response.UserId,
                Action = response.Action,
                CheckInAt = response.CheckInAt,
                CheckOutAt = response.CheckOutAt
            });
    }

    [HttpPost("assign")]
    public async Task<IActionResult> Assign(CardAssignApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _cardService.AssignAsync(
            new CardAssignRequest { UserId = request.UserId, CardUid = request.CardUid },
            cancellationToken);

        return Ok(ToApiResponse(response));
    }

    [HttpPost("delete")]
    public async Task<IActionResult> Delete(CardDeleteApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _cardService.DeleteAsync(
            new CardDeleteRequest { CardUid = request.CardUid },
            cancellationToken);

        return Ok(ToApiResponse(response));
    }

    [HttpPost("list_by_user")]
    public async Task<IActionResult> ListByUser(UserApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _cardService.ListByUserAsync(
            new UserRequest { UserId = request.UserId },
            cancellationToken);

        return Ok(ToApiResponse(response));
    }

    [HttpPost("delete_all_by_user")]
    public async Task<IActionResult> DeleteAllByUser(UserApiRequest request, CancellationToken cancellationToken)
    {
        var response = await _cardService.DeleteAllByUserAsync(
            new UserRequest { UserId = request.UserId },
            cancellationToken);

        return Ok(ToApiResponse(response));
    }

    private static CardApiResponse ToApiResponse(CardResponse response) =>
        new()
        {
            CardUid = response.CardUid,
            UserId = response.UserId
        };

    private static CardListByUserApiResponse ToApiResponse(CardListByUserResponse response) =>
        new()
        {
            UserId = response.UserId,
            CardUids = response.CardUids
        };
}
