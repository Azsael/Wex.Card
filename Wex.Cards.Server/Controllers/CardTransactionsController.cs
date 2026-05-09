using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Wex.Cards.Transactions.Models;
using Wex.Cards.Transactions.Transactions;
using Wex.Cards.Transactions.Transactions.Models;

namespace Wex.Cards.Server.Controllers;

[ApiController]
[Route("cards")]
public class CardTransactionsController(ITransactionService transactions) : ControllerBase
{
    [HttpGet("{id:long}/transactions")]
    public async Task<IReadOnlyCollection<PurchaseTransactionDto>> GetTransactions([FromRoute] long id, CancellationToken cancellationToken = default)
    {
        return await transactions.GetTransactions(id, cancellationToken);
    }

    [HttpPost("{id:long}/transactions")]
    public async Task<ActionResult<PurchaseTransactionDto>> RecordPurchase(
        [FromRoute] long id,
        [FromBody] RecordPurchaseTransactionRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var transaction = await transactions.RecordPurchase(id, request, cancellationToken);
            return Ok(transaction);
        }
        catch (ValidationException ex)
        {
            return ValidationProblem(detail: ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (DomainRuleException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("~/transactions/{transactionId:long}")]
    public async Task<ActionResult<PurchaseTransactionDto>> GetTransaction(
        [FromRoute] long transactionId,
        [FromQuery] string? currency,
        [FromQuery] string? country,
        CancellationToken cancellationToken = default)
    {
        var outcome = await transactions.GetTransaction(transactionId, currency, country, cancellationToken);
        return outcome switch
        {
            NotFoundOutcome<PurchaseTransactionDto> => NotFound(),
            BadRequestOutcome<PurchaseTransactionDto> bad => BadRequest(new { error = bad.Message }),
            OkOutcome<PurchaseTransactionDto> ok => Ok(ok.Value),
            _ => Problem(statusCode: 500),
        };
    }
}
