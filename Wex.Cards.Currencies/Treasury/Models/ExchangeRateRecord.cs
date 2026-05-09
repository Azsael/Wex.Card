namespace Wex.Cards.Currencies.Treasury.Models;

public sealed class ExchangeRateRecord
{
    public required DateTime EffectiveDate { get; init; }

    public required decimal ExchangeRate { get; init; }

    public required string Currency { get; init; }

    public required string Country { get; init; }
}
