using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using Microsoft.EntityFrameworkCore.Storage;
using Wex.Cards.Domain.Constants;
using Wex.Cards.Domain.Context;
using Wex.Cards.Domain.Entities;

namespace Wex.Cards.Migrator;

internal sealed class CardSeedDataService(
    IDbContextFactory<CardDbContext> factory,
    IHostEnvironment environment,
    ILogger<CardSeedDataService> logger) : ICardSeedDataService
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (!environment.IsDevelopment())
        {
            logger.LogInformation("Skipping seed data because environment is '{EnvironmentName}'.", environment.EnvironmentName);
            return;
        }

        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken);

        var hasCards = await dbContext.Cards.AnyAsync(cancellationToken);
        if (hasCards)
        {
            logger.LogInformation("Skipping seed data because cards already exist.");
            return;
        }

        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            var random = new Random(9731);
            var cardsToCreate = random.Next(20, 36);
            var cards = new List<Card>(cardsToCreate);

            for (var i = 0; i < cardsToCreate; i++)
            {
                var creditLimit = decimal.Round(random.Next(1000, 10000) + random.Next(0, 100) / 100m, 2);
                var card = new Card
                {
                    CreditLimit = creditLimit,
                    Currency = CurrencyCodes.USD,
                    Transactions = [],
                };

                var txCount = random.Next(1, 13);
                var remaining = creditLimit;
                for (var j = 0; j < txCount; j++)
                {
                    if (remaining <= 5m)
                    {
                        break;
                    }

                    var maxForThisTx = decimal.Round(Math.Min(remaining, creditLimit * 0.35m), 2);
                    var raw = (decimal)random.NextDouble() * maxForThisTx;
                    var amount = Math.Max(5m, raw);

                    if (amount > remaining)
                    {
                        amount = remaining;
                    }

                    card.Transactions.Add(new PurchaseTransaction
                    {
                        Amount = amount,
                        Currency = CurrencyCodes.USD,
                        Description = $"Seed transaction {j + 1} for card {i + 1}",
                        TransactionDate = DateTime.UtcNow.AddDays(-random.Next(0, 180)),
                    });

                    remaining -= amount;
                }

                cards.Add(card);
            }

            await dbContext.Cards.AddRangeAsync(cards, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation("Seeded {CardCount} cards with variable transaction counts.", cards.Count);
        });
    }
}
