using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Wex.Cards.Transactions.Cards;
using Wex.Cards.Transactions.Cards.Models;
using Wex.Cards.Transactions.Models;

namespace Wex.Cards.Server.Controllers;

[ApiController]
[Route("cards")]
public class CardsController(ICardService cardService) : ControllerBase
{
    [HttpGet]
    public Task<IList<CardDto>> GetAll(CancellationToken cancellationToken = default)
    {
        return cardService.GetCards(cancellationToken);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<CardDto>> GetCard(
        [FromRoute] long id,
        [FromQuery] string? currency = null,
        [FromQuery] string? country = null,
        CancellationToken cancellationToken = default)
    {
        var outcome = await cardService.GetCard(id, currency, country, cancellationToken);
        return outcome switch
        {
            NotFoundOutcome<CardDto> => NotFound(),
            BadRequestOutcome<CardDto> bad => BadRequest(new { error = bad.Message }),
            OkOutcome<CardDto> ok => Ok(ok.Value),
            _ => Problem(statusCode: 500),
        };
    }

    [HttpGet("{id:long}/Balance")]
    public async Task<ActionResult<CardBalanceDto>> GetCardBalance(
        [FromRoute] long id,
        [FromQuery] string? currency = null,
        [FromQuery] string? country = null,
        CancellationToken cancellationToken = default)
    {
        var outcome = await cardService.GetBalance(id, currency, country, cancellationToken);
        return outcome switch
        {
            NotFoundOutcome<CardBalanceDto> => NotFound(),
            BadRequestOutcome<CardBalanceDto> bad => BadRequest(new { error = bad.Message }),
            OkOutcome<CardBalanceDto> ok => Ok(ok.Value),
            _ => Problem(statusCode: 500),
        };
    }

    [HttpPost]
    public async Task<ActionResult<CardDto>> Create([FromBody] CreateCardRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var card = await cardService.Create(request, cancellationToken);
            return CreatedAtAction(nameof(GetCard), new { id = card.CardId }, card);
        }
        catch (ValidationException ex)
        {
            return ValidationProblem(detail: ex.Message);
        }
    }
}
