using Wex.Cards.Currencies.Treasury.Models;

namespace Wex.Cards.Currencies.Treasury;

public interface ITreasuryExchangeRateClient
{
    Task<IReadOnlyCollection<ExchangeRateRecord>> GetRates(ExchangeRateFilter filter, CancellationToken cancellationToken = default);
}
