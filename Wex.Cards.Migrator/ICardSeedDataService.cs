namespace Wex.Cards.Migrator;

public interface ICardSeedDataService
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}