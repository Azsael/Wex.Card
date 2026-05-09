namespace Wex.Cards.Transactions.Transactions.Models;

public sealed record ConvertedTransactionDto
{
    public required decimal Amount { get; init; }
    public required string Currency { get; init; }
    public required string Country { get; init; }
    public required decimal ExchangeRate { get; init; }
}