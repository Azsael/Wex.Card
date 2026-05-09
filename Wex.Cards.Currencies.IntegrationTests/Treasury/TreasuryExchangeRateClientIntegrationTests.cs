using FluentAssertions;
using Wex.Cards.Currencies.Treasury;
using Wex.Cards.Currencies.Treasury.Models;

namespace Wex.Cards.Currencies.IntegrationTests.Treasury;

public class TreasuryExchangeRateClientIntegrationTests
{
    [Fact]
    public async Task GetRates_ReturnsRatesFromTreasuryApi()
    {
        using var httpClient = new HttpClient
        {
            BaseAddress = new Uri("https://api.fiscaldata.treasury.gov/services/api/fiscal_service/v1/accounting/od/rates_of_exchange")
        };

        var client = new TreasuryExchangeRateClient(httpClient);
        var results = await client.GetRates(
            new ExchangeRateFilter
            {
                Currency = "Euro",
                OnOrBefore = new DateTime(2024, 12, 31),
                OnOrAfter = new DateTime(2024, 01, 01),
            },
            CancellationToken.None);

        results.Should().NotBeEmpty();
        results.Should().OnlyContain(x => x.ExchangeRate > 0);
    }

    [Fact]
    public async Task GetRates_WithCountryFilter_ReturnsCountryRows()
    {
        using var httpClient = new HttpClient
        {
            BaseAddress = new Uri("https://api.fiscaldata.treasury.gov/services/api/fiscal_service/v1/accounting/od/rates_of_exchange")
        };

        var client = new TreasuryExchangeRateClient(httpClient);
        var results = await client.GetRates(
            new ExchangeRateFilter
            {
                Country = "Australia",
                OnOrBefore = new DateTime(2024, 12, 31),
                OnOrAfter = new DateTime(2024, 01, 01),
                PageSize = 50,
            },
            CancellationToken.None);

        results.Should().NotBeEmpty();
        results.Should().OnlyContain(x => x.Country.Equals("Australia", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetRates_WithCurrencyAndCountry_ReturnsOnlyMatchingRowsWhenPresent()
    {
        using var httpClient = new HttpClient
        {
            BaseAddress = new Uri("https://api.fiscaldata.treasury.gov/services/api/fiscal_service/v1/accounting/od/rates_of_exchange")
        };

        var client = new TreasuryExchangeRateClient(httpClient);
        var results = await client.GetRates(
            new ExchangeRateFilter
            {
                Currency = "Australian Dollar",
                Country = "Australia",
                OnOrBefore = new DateTime(2024, 12, 31),
                OnOrAfter = new DateTime(2024, 01, 01),
                PageSize = 50,
            },
            CancellationToken.None);

        results.Should().OnlyContain(x =>
            x.Country.Equals("Australia", StringComparison.OrdinalIgnoreCase) &&
            x.Currency.Equals("Australian Dollar", StringComparison.OrdinalIgnoreCase));
    }
}
