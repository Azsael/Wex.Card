using Wex.Cards.Transactions.Cards.Models;
using Wex.Cards.Transactions.Models;

namespace Wex.Cards.Transactions.Cards;

public interface ICardService
{
    Task<IList<CardDto>> GetCards(CancellationToken cancellationToken = default);
    Task<Outcome<CardDto>> GetCard(long id, string? currency = null, string? country = null, CancellationToken cancellationToken = default);
    Task<Outcome<CardBalanceDto>> GetBalance(long id, string? currency = null, string? country = null, CancellationToken cancellationToken = default);

    Task<CardDto> Create(CreateCardRequest request, CancellationToken cancellationToken = default);
}
    