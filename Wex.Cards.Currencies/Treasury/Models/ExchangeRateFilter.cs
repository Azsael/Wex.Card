namespace Wex.Cards.Currencies.Treasury.Models;

public sealed record ExchangeRateFilter
{
    public string? Currency { get; init; }

    public string? Country { get; init; }

    public DateTime? OnOrBefore { get; init; }

    public DateTime? OnOrAfter { get; init; }

    public int PageSize { get; init; } = 200;
}
