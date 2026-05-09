using FluentAssertions;
using NSubstitute;
using Wex.Cards.Currencies.Conversion;
using Wex.Cards.Currencies.Conversion.Models;
using Wex.Cards.Currencies.Treasury;
using Wex.Cards.Currencies.Treasury.Models;

namespace Wex.Cards.Currencies.UnitTests.Conversion;

public class CurrencyConversionServiceTests
{
    private readonly ITreasuryExchangeRateClient _rateClient = Substitute.For<ITreasuryExchangeRateClient>();
    private readonly CurrencyConversionService _service;

    public CurrencyConversionServiceTests()
    {
        _service = new CurrencyConversionService(_rateClient);
    }

    [Fact]
    public async Task ConvertCurrentAmount_UsesLatestRate()
    {
        _rateClient.GetRates(Arg.Is<ExchangeRateFilter>(x =>
                x.Currency == "AUD"
                && x.Country == null
                && !x.OnOrBefore.HasValue
                && !x.OnOrAfter.HasValue),
            Arg.Any<CancellationToken>())
            .Returns(
            [
                new ExchangeRateRecord { EffectiveDate = new DateTime(2024, 01, 01), ExchangeRate = 1.50m, Currency = "AUD", Country = "Australia" },
                new ExchangeRateRecord { EffectiveDate = new DateTime(2024, 02, 01), ExchangeRate = 1.70m, Currency = "AUD", Country = "Australia" }
            ]);

        var result = await _service.ConvertCurrentAmount(100m, "AUD", null, CancellationToken.None);

        result.OriginalAmount.Should().Be(100m);
        result.ExchangeRate.Should().Be(1.70m);
        result.Amount.Should().Be(170m);
        result.Currency.Should().Be("AUD");
        result.Country.Should().Be("Australia");
        result.ExchangeDate.Should().Be(new DateTime(2024, 02, 01));
    }

    [Fact]
    public async Task ConvertCurrentAmount_RequiresCurrencyOrCountry()
    {
        var action = () => _service.ConvertCurrentAmount(100m, null, null, CancellationToken.None);
        await action.Should().ThrowAsync<CurrencyConversionException>()
            .WithMessage("*At least one of currency or country must be provided*");
    }

    [Fact]
    public async Task ConvertCurrentAmount_ThrowsOnNonDistinctCurrencyCountry()
    {
        _rateClient.GetRates(Arg.Any<ExchangeRateFilter>(), Arg.Any<CancellationToken>())
            .Returns(
            [
                new ExchangeRateRecord { EffectiveDate = new DateTime(2024, 02, 01), ExchangeRate = 1.70m, Currency = "AUD", Country = "Australia" },
                new ExchangeRateRecord { EffectiveDate = new DateTime(2024, 02, 01), ExchangeRate = 0.90m, Currency = "EUR", Country = "Euro Zone" }
            ]);

        var action = () => _service.ConvertCurrentAmount(100m, null, "Australia", CancellationToken.None);
        await action.Should().ThrowAsync<CurrencyConversionException>()
            .WithMessage("*not distinct by currency/country*");
    }

    [Fact]
    public async Task ConvertTransactionAmount_UsesNearestPriorRateWithinSixMonths()
    {
        var transactionDate = new DateTime(2024, 07, 15);

        _rateClient.GetRates(Arg.Is<ExchangeRateFilter>(x =>
                x.Currency == "EUR"
                && x.OnOrBefore == transactionDate
                && x.OnOrAfter == transactionDate.AddMonths(-6)),
            Arg.Any<CancellationToken>())
            .Returns(
            [
                new ExchangeRateRecord { EffectiveDate = new DateTime(2024, 01, 10), ExchangeRate = 0.70m, Currency = "EUR", Country = "Euro Zone" },
                new ExchangeRateRecord { EffectiveDate = new DateTime(2024, 07, 10), ExchangeRate = 0.90m, Currency = "EUR", Country = "Euro Zone" }
            ]);

        var result = await _service.ConvertTransactionAmount(200m, "EUR", null, transactionDate, CancellationToken.None);

        result.Amount.Should().Be(180m);
        result.ExchangeDate.Should().Be(new DateTime(2024, 07, 10));
    }

    [Fact]
    public async Task ConvertTransactionAmount_ThrowsWhenNoRateInWindow()
    {
        var transactionDate = new DateTime(2025, 01, 10);

        _rateClient.GetRates(Arg.Any<ExchangeRateFilter>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<ExchangeRateRecord>());

        var action = () => _service.ConvertTransactionAmount(30m, "JPY", null, transactionDate, CancellationToken.None);

        await action.Should().ThrowAsync<CurrencyConversionException>()
            .WithMessage("*cannot be converted*");
    }
}
