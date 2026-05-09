using Wex.Cards.Currencies.Conversion.Models;
using Wex.Cards.Currencies.Treasury;
using Wex.Cards.Currencies.Treasury.Models;

namespace Wex.Cards.Currencies.Conversion;

internal sealed class CurrencyConversionService(ITreasuryExchangeRateClient rateClient) : ICurrencyConversionService
{
    /// <inheritdoc />
    public async Task<ConvertedCurrency> ConvertCurrentAmount(
        decimal amount,
        string? currency,
        string? country,
        CancellationToken cancellationToken = default)
    {
        EnsureAtLeastOneFilter(currency, country);

        var rates = await rateClient.GetRates(
            new ExchangeRateFilter
            {
                Currency = currency,
                Country = country,
            },
            cancellationToken);

        var selectedRate = SelectDistinctRate(rates);
        if (selectedRate is null)
        {
            throw new CurrencyConversionException("No exchange rate available for the provided filter.");
        }

        return BuildConvertedCurrency(amount, selectedRate);
    }

    /// <inheritdoc />
    public async Task<ConvertedCurrency> ConvertTransactionAmount(
        decimal amount,
        string? currency,
        string? country,
        DateTime transactionDate,
        CancellationToken cancellationToken = default)
    {
        EnsureAtLeastOneFilter(currency, country);

        var onOrBefore = transactionDate.Date;
        var onOrAfter = transactionDate.Date.AddMonths(-6);

        var rates = await rateClient.GetRates(
            new ExchangeRateFilter
            {
                Currency = currency,
                Country = country,
                OnOrBefore = onOrBefore,
                OnOrAfter = onOrAfter,
            },
            cancellationToken);

        var selectedRate = SelectDistinctRate(
            rates
                .Where(x => x.EffectiveDate <= onOrBefore && x.EffectiveDate >= onOrAfter)
                .ToArray());

        if (selectedRate is null)
        {
            throw new CurrencyConversionException(
                "Transaction cannot be converted because no exchange rate exists within 6 months on or before the transaction date.");
        }

        return BuildConvertedCurrency(amount, selectedRate);
    }

    private static void EnsureAtLeastOneFilter(string? currency, string? country)
    {
        if (string.IsNullOrWhiteSpace(currency) && string.IsNullOrWhiteSpace(country))
        {
            throw new CurrencyConversionException("At least one of currency or country must be provided.");
        }
    }

    private static ExchangeRateRecord? SelectDistinctRate(IReadOnlyCollection<ExchangeRateRecord> rates)
    {
        if (rates.Count == 0)
        {
            return null;
        }

        var distinctPairs = rates
            .Select(x => $"{x.Country}-{x.Currency}")
            .Distinct(StringComparer.Ordinal)
            .Count();

        if (distinctPairs > 1)
        {
            throw new CurrencyConversionException("Exchange rates are not distinct by currency/country for the provided filter.");
        }

        return rates.OrderByDescending(x => x.EffectiveDate).First();
    }

    private static ConvertedCurrency BuildConvertedCurrency(decimal originalAmount, ExchangeRateRecord rate)
    {
        return new ConvertedCurrency
        {
            OriginalAmount = originalAmount,
            ExchangeRate = rate.ExchangeRate,
            Currency = rate.Currency,
            Country = rate.Country,
            Amount = originalAmount * rate.ExchangeRate,
            ExchangeDate = rate.EffectiveDate,
        };
    }
}
