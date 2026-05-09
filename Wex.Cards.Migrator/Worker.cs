using Microsoft.EntityFrameworkCore;
using Wex.Cards.Domain.Context;

namespace Wex.Cards.Migrator;

public class Worker(
    IServiceProvider serviceProvider,
    IHostApplicationLifetime hostApplicationLifetime,
    ICardSeedDataService seedDataService,
    ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CardDbContext>();
        await RunMigrationAsync(dbContext, stoppingToken);
        await seedDataService.SeedAsync(stoppingToken);
        logger.LogInformation("Database migration complete.");
        hostApplicationLifetime.StopApplication();
    }

    private static async Task RunMigrationAsync(
        CardDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        });
    }

}
