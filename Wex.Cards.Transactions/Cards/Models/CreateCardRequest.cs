namespace Wex.Cards.Transactions.Cards.Models;

public sealed record CreateCardRequest
{
    public required decimal CreditLimit { get; init; }
}
