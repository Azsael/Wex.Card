using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Wex.Cards.Currencies.Treasury.Models;

namespace Wex.Cards.Currencies.Treasury;

internal sealed class TreasuryExchangeRateClient(HttpClient httpClient) : ITreasuryExchangeRateClient
{
    public async Task<IReadOnlyCollection<ExchangeRateRecord>> GetRates(
        ExchangeRateFilter filter,
        CancellationToken cancellationToken = default)
    {
        var filters = new List<string>();

        if (!string.IsNullOrWhiteSpace(filter.Currency))
        {
            filters.Add($"currency:eq:{filter.Currency.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(filter.Country))
        {
            filters.Add($"country:eq:{filter.Country.Trim()}");
        }

        if (filter.OnOrBefore.HasValue)
        {
            filters.Add($"effective_date:lte:{filter.OnOrBefore.Value:yyyy-MM-dd}");
        }

        if (filter.OnOrAfter.HasValue)
        {
            filters.Add($"effective_date:gte:{filter.OnOrAfter.Value:yyyy-MM-dd}");
        }

        var requestUri = $"?format=json&fields=effective_date,currency,country,exchange_rate&sort=-effective_date&page[size]={filter.PageSize}";
        if (filters.Count > 0)
        {
            requestUri += $"&filter={Uri.EscapeDataString(string.Join(",", filters))}";
        }
        
        using var response = await httpClient.GetAsync(requestUri, cancellationToken);
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<TreasuryResponse>(cancellationToken: cancellationToken);
        if (payload?.Data is null)
        {
            return [];
        }

        return payload.Data
            .Where(x => decimal.TryParse(x.ExchangeRate, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
            .Select(x => new ExchangeRateRecord
            {
                EffectiveDate = x.EffectiveDate,
                ExchangeRate = decimal.Parse(x.ExchangeRate, CultureInfo.InvariantCulture),
                Currency = x.Currency,
                Country = x.Country,
            })
            .ToArray();
    }

    private sealed class TreasuryResponse
    {
        [JsonPropertyName("data")]
        public List<TreasuryRateDto>? Data { get; init; }
    }

    private sealed class TreasuryRateDto
    {
        [JsonPropertyName("effective_date")]
        public required DateTime EffectiveDate { get; init; }

        [JsonPropertyName("currency")]
        public required string Currency { get; init; }

        [JsonPropertyName("country")]
        public required string Country { get; init; }

        [JsonPropertyName("exchange_rate")]
        public required string ExchangeRate { get; init; }
    }
}
