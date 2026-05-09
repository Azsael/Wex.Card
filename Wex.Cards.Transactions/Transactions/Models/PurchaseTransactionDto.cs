namespace Wex.Cards.Transactions.Transactions.Models;

public sealed record PurchaseTransactionDto
{
    public required long Id { get; init; }
    public required long CardId { get; init; }
    public required string? Description { get; init; }
    public required DateTime TransactionDate { get; init; }
    public required decimal Amount { get; init; }
    public required string Currency { get; init; }
    public required DateTime CreatedOn { get; init; }
    public ConvertedTransactionDto? Converted { get; init; }
}