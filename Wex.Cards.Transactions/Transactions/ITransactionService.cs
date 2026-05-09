using Wex.Cards.Transactions.Models;
using Wex.Cards.Transactions.Transactions.Models;

namespace Wex.Cards.Transactions.Transactions;

public interface ITransactionService
{
    Task<PurchaseTransactionDto> RecordPurchase(long cardId, RecordPurchaseTransactionRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PurchaseTransactionDto>> GetTransactions(long cardId, CancellationToken cancellationToken = default);

    Task<Outcome<PurchaseTransactionDto>> GetTransaction(long transactionId, string? currency, string? country, CancellationToken cancellationToken = default);
}
