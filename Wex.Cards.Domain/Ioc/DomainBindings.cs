using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wex.Cards.Domain.Context;

namespace Wex.Cards.Domain.Ioc;

public static class DomainBindings
{
    public static IServiceCollection AddCardDomain(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CardDb")
            ?? "Data Source=wex.cards.db";

        services.AddDbContext<CardDbContext>(options => options.UseSqlite(connectionString), ServiceLifetime.Scoped, ServiceLifetime.Singleton);
        services.AddDbContextFactory<CardDbContext>(options => options.UseSqlite(connectionString));

        return services;
    }
}
