using Wex.Cards.Currencies.Conversion.Models;

namespace Wex.Cards.Currencies.Conversion;

public interface ICurrencyConversionService
{
    /// <summary>
    /// Converts a current USD amount using the latest available exchange rate.
    /// </summary>
    /// <param name="amount">Dollar amount in USD to convert.</param>
    /// <param name="currency">Optional target currency filter (for example, Euro, Peso).</param>
    /// <param name="country">Optional country filter to disambiguate rates.</param>
    /// <param name="cancellationToken">Cancellation token for the async request.</param>
    /// <returns>A populated converted currency result with exchange metadata.</returns>
    /// <exception cref="CurrencyConversionException">
    /// Thrown when both <paramref name="currency"/> and <paramref name="country"/> are missing, when no rate is found,
    /// or when returned rates are not distinct for currency/country.
    /// </exception>
    Task<ConvertedCurrency> ConvertCurrentAmount(
        decimal amount,
        string? currency,
        string? country,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Converts a USD transaction amount using rates on or before the transaction date within the prior 6 months.
    /// </summary>
    /// <param name="amount">Dollar amount in USD to convert.</param>
    /// <param name="currency">Optional target currency filter (for example, Euro, Peso).</param>
    /// <param name="country">Optional country filter to disambiguate rates.</param>
    /// <param name="transactionDate">Transaction date used to select historical rates.</param>
    /// <param name="cancellationToken">Cancellation token for the async request.</param>
    /// <returns>A populated converted currency result with exchange metadata.</returns>
    /// <exception cref="CurrencyConversionException">
    /// Thrown when both <paramref name="currency"/> and <paramref name="country"/> are missing, when no eligible
    /// historical rate exists, or when returned rates are not distinct for currency/country.
    /// </exception>
    Task<ConvertedCurrency> ConvertTransactionAmount(
        decimal amount,
        string? currency,
        string? country,
        DateTime transactionDate,
        CancellationToken cancellationToken = default);
}
