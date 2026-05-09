namespace Wex.Cards.Currencies.Ioc;

public sealed class TreasuryApiOptions
{
    public const string SectionName = "TreasuryApi";

    public Uri BaseUrl { get; set; } = new("https://api.fiscaldata.treasury.gov/services/api/fiscal_service/v1/accounting/od/rates_of_exchange");
}
