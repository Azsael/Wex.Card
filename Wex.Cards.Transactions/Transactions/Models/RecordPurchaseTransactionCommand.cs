namespace Wex.Cards.Transactions.Transactions.Models;

internal sealed record RecordPurchaseTransactionCommand(long CardId, RecordPurchaseTransactionRequest Request);
