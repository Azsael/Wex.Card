using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Wex.Cards.Domain.Context;

public class CardDbContextFactory : IDesignTimeDbContextFactory<CardDbContext>
{
    public CardDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<CardDbContext>();
        builder.UseSqlite("Data Source=wex.cards.db");
        return new CardDbContext(builder.Options);
    }
}
