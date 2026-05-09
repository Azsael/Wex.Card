namespace Wex.Cards.Transactions.Cards.Models;

public sealed record CardBalanceDto
{
    public required long CardId { get; init; }
    public required decimal Balance { get; init; }
    public required string Currency { get; init; }
    public required decimal ExchangeRate { get; init; }
}
