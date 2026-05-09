using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Wex.Cards.Domain.Context;

namespace Wex.Cards.Transactions.Transactions.Models;

internal sealed class RecordPurchaseTransactionCommandValidator : AbstractValidator<RecordPurchaseTransactionCommand>
{
    public RecordPurchaseTransactionCommandValidator(CardDbContext db)
    {
        RuleFor(x => x.Request.Description)
            .NotEmpty()
            .MaximumLength(500);

        RuleFor(x => x.Request.Amount)
            .GreaterThan(0);

        RuleFor(x => x.CardId).MustAsync(async (cardId, ct) =>
        {
            return await db.Cards
                .AsNoTracking()
                .AnyAsync(c => c.Id == cardId, ct);
        }).WithMessage("Card was not found.").DependentRules(() =>
        {
            RuleFor(x => x.CardId).MustAsync(async (command, cardId, ct) =>
            {
                var currentSpend = await db.Cards
                    .Where(x => x.Id == cardId)
                    .Select(x => new { CreditLimit = x.CreditLimit, Balance = x.Transactions!.Sum(y => y.Amount)})
                    .FirstAsync(ct);

                var nextSpend = currentSpend.Balance + command.Request.Amount;

                return nextSpend <= currentSpend.CreditLimit;
            }).WithMessage("Transaction would exceed card credit limit.");
        });
    }
}
