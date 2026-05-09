namespace Wex.Cards.Transactions.Transactions.Models;

public sealed record RecordPurchaseTransactionRequest
{
    public required decimal Amount { get; init; }
    public required DateTime TransactionDate { get; init; }
    public required string? Description { get; init; }
}
