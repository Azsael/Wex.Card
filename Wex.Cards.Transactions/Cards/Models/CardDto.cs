namespace Wex.Cards.Transactions.Cards.Models;

public sealed record CardDto
{
    public required long CardId { get; init; }
    public required decimal CreditLimit { get; init; }
    public required string Currency { get; init; }
    public required DateTime CreatedOn { get; init; }
}
