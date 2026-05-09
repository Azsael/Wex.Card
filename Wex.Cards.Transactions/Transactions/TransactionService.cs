using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Wex.Cards.Currencies.Conversion;
using Wex.Cards.Currencies.Conversion.Models;
using Wex.Cards.Domain.Constants;
using Wex.Cards.Domain.Context;
using Wex.Cards.Domain.Entities;
using Wex.Cards.Transactions.Models;
using Wex.Cards.Transactions.Transactions.Models;

namespace Wex.Cards.Transactions.Transactions;

internal sealed class TransactionService(
    CardDbContext dbContext,
    IValidator<RecordPurchaseTransactionCommand> createTransactionValidator,
    ICurrencyConversionService currencyConversion) : ITransactionService
{
    public async Task<PurchaseTransactionDto> RecordPurchase(long cardId, RecordPurchaseTransactionRequest request, CancellationToken cancellationToken = default)
    {
        await createTransactionValidator.ValidateAndThrowAsync(
            new RecordPurchaseTransactionCommand(cardId, request),
            cancellationToken);

        var transaction = new PurchaseTransaction
        {
            CardId = cardId,
            Amount = request.Amount,
            Currency = CurrencyCodes.USD,
            Description = request.Description?.Trim(),
            TransactionDate = request.TransactionDate,
        };

        dbContext.PurchaseTransactions.Add(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Map(transaction);
    }

    public async Task<IReadOnlyList<PurchaseTransactionDto>> GetTransactions(long cardId, CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.PurchaseTransactions
            .AsNoTracking()
            .Where(x => x.CardId == cardId)
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.Id)
            .ToArrayAsync(cancellationToken);

        return rows.Select(Map).ToArray();
    }

    public async Task<Outcome<PurchaseTransactionDto>> GetTransaction(
        long transactionId,
        string? currency,
        string? country,
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.PurchaseTransactions.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == transactionId, cancellationToken);
        if (transaction is null)
        {
            return new NotFoundOutcome<PurchaseTransactionDto>();
        }

        var dto = Map(transaction);

        if (string.IsNullOrWhiteSpace(currency) && string.IsNullOrWhiteSpace(country))
        {
            return new OkOutcome<PurchaseTransactionDto>(dto);
        }
        
        try
        {
            var converted = await currencyConversion.ConvertTransactionAmount(
                transaction.Amount,
                currency,
                country,
                transaction.TransactionDate,
                cancellationToken);

            return new OkOutcome<PurchaseTransactionDto>(dto with 
            {
                Converted = new()
                {
                    Currency = converted.Currency,
                    Country = converted.Country,
                    ExchangeRate = converted.ExchangeRate,
                    Amount = converted.Amount,
                }
            });
        }
        catch (CurrencyConversionException ex)
        {
            return new BadRequestOutcome<PurchaseTransactionDto>(ex.Message);
        }
    }

    private static PurchaseTransactionDto Map(PurchaseTransaction transaction) =>
        new()
        {
            Id = transaction.Id,
            CardId = transaction.CardId,
            Description = transaction.Description!,
            TransactionDate = transaction.TransactionDate,
            Amount = transaction.Amount,
            Currency = transaction.Currency,
            CreatedOn = transaction.CreatedOn,
        };
}
