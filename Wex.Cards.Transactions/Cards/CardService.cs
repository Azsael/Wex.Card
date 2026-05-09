using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Wex.Cards.Currencies.Conversion;
using Wex.Cards.Currencies.Conversion.Models;
using Wex.Cards.Domain.Constants;
using Wex.Cards.Domain.Context;
using Wex.Cards.Domain.Entities;
using Wex.Cards.Transactions.Cards.Models;
using Wex.Cards.Transactions.Models;

namespace Wex.Cards.Transactions.Cards;

internal sealed class CardService(
    CardDbContext dbContext,
    ICurrencyConversionService currencyConversion,
    IValidator<CreateCardRequest> createCardValidator) : ICardService
{
    public async Task<IList<CardDto>> GetCards(CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.Cards
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToArrayAsync(cancellationToken);

        return rows
            .Select(card => new CardDto
            {
                CardId = card.Id,
                CreditLimit = card.CreditLimit,
                Currency = card.Currency,
                CreatedOn = card.CreatedOn,
            })
            .ToArray();
    }

    public async Task<Outcome<CardDto>> GetCard(long id, string? currency = null, string? country = null, CancellationToken cancellationToken = default)
    {
        var card = await dbContext.Cards.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (card is null)
        {
            return new NotFoundOutcome<CardDto>();
        }

        return new OkOutcome<CardDto>(new CardDto
        {
            CardId = card.Id,
            CreditLimit = card.CreditLimit,
            Currency = card.Currency,
            CreatedOn = card.CreatedOn,
        });
    }

    public async Task<CardDto> Create(CreateCardRequest request, CancellationToken cancellationToken = default)
    {
        await createCardValidator.ValidateAndThrowAsync(request, cancellationToken);

        var card = new Card
        {
            CreditLimit = request.CreditLimit,
            Currency = CurrencyCodes.USD,
        };

        dbContext.Cards.Add(card);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new CardDto
        {
            CardId = card.Id,
            CreditLimit = card.CreditLimit,
            Currency = card.Currency,
            CreatedOn = card.CreatedOn,
        };
    }

    public async Task<Outcome<CardBalanceDto>> GetBalance(long id, string? currency = null, string? country = null, CancellationToken cancellationToken = default)
    {
        var card = await dbContext.Cards.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (card is null)
        {
            return new NotFoundOutcome<CardBalanceDto>();
        }

        var spend = await dbContext.PurchaseTransactions
            .Where(x => x.CardId == card.Id)
            .SumAsync(x => x.Amount, cancellationToken);

        var balance = card.CreditLimit - spend;

        if (string.IsNullOrWhiteSpace(currency) && string.IsNullOrWhiteSpace(country))
        {
            return new OkOutcome<CardBalanceDto>(new CardBalanceDto
            {
                CardId = card.Id,
                Balance = balance,
                Currency = card.Currency,
                ExchangeRate = 1m,
            });
        }

        try
        {
            var convertedBalance = await currencyConversion.ConvertCurrentAmount(balance, currency, country, cancellationToken);

            return new OkOutcome<CardBalanceDto>(new CardBalanceDto
            {
                CardId = card.Id,
                Balance = convertedBalance.Amount,
                Currency = $"{convertedBalance.Country}-{convertedBalance.Currency}",
                ExchangeRate = convertedBalance.ExchangeRate,
            });
        }
        catch (CurrencyConversionException ex)
        {
            return new BadRequestOutcome<CardBalanceDto>(ex.Message);
        }
    }

}
