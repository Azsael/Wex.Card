namespace Wex.Cards.Currencies.Conversion.Models;

public sealed class ConvertedCurrency
{
    public required decimal OriginalAmount { get; init; }

    public required decimal ExchangeRate { get; init; }

    public required string Currency { get; init; }

    public required string Country { get; init; }

    public required decimal Amount { get; init; }

    public required DateTime ExchangeDate { get; init; }
}
