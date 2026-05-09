using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wex.Cards.Currencies.Conversion;
using Wex.Cards.Currencies.Treasury;

namespace Wex.Cards.Currencies.Ioc;

public static class CurrencyBindings
{
    public static IServiceCollection AddCardCurrencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<TreasuryApiOptions>(configuration.GetSection(TreasuryApiOptions.SectionName));

        var options = configuration.GetSection(TreasuryApiOptions.SectionName).Get<TreasuryApiOptions>() ?? new TreasuryApiOptions();
        
        services.AddHttpClient<ITreasuryExchangeRateClient, TreasuryExchangeRateClient>(client =>
        {
            client.BaseAddress = options.BaseUrl;
        });

        services.AddScoped<ICurrencyConversionService, CurrencyConversionService>();

        return services;
    }
}
