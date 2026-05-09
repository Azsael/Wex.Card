using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Wex.Cards.Currencies.Conversion;
using Wex.Cards.Currencies.Conversion.Models;
using Wex.Cards.Domain.Constants;
using Wex.Cards.Domain.Context;
using Wex.Cards.Transactions.Cards;
using Wex.Cards.Transactions.Cards.Models;
using Wex.Cards.Transactions.Models;

namespace Wex.Cards.Transactions.UnitTests.Cards;

public class CardServicesTests
{
    [Fact]
    public async Task Create_SetsCreditLimitCurrencyAndCardId()
    {
        await using var db = CreateContext();
        var cardService = CreateCardService(db);

        var result = await cardService.Create(
            new CreateCardRequest { CreditLimit = 500m },
            CancellationToken.None);

        result.CardId.Should().BeGreaterThan(0);
        result.CreditLimit.Should().Be(500m);
        result.Currency.Should().Be(CurrencyCodes.USD);
    }

    [Fact]
    public async Task GetCards_ReturnsCreatedCards()
    {
        await using var db = CreateContext();
        var cardService = CreateCardService(db);

        (await cardService.GetCards(CancellationToken.None)).Should().BeEmpty();

        await cardService.Create(new CreateCardRequest { CreditLimit = 100m }, CancellationToken.None);

        var list = await cardService.GetCards(CancellationToken.None);
        list.Should().ContainSingle();
        list[0].CreditLimit.Should().Be(100m);
    }

    [Fact]
    public async Task GetCard_ReturnsNotFound_WhenMissing()
    {
        await using var db = CreateContext();
        var cardService = CreateCardService(db);

        var outcome = await cardService.GetCard(999);

        outcome.Should().BeOfType<NotFoundOutcome<CardDto>>();
    }

    [Fact]
    public async Task GetCard_ReturnsOk_WhenExists()
    {
        await using var db = CreateContext();
        var cardService = CreateCardService(db);

        var created = await cardService.Create(new CreateCardRequest { CreditLimit = 75m }, CancellationToken.None);

        var outcome = await cardService.GetCard(created.CardId);

        var ok = outcome.Should().BeOfType<OkOutcome<CardDto>>().Subject;
        ok.Value.CreditLimit.Should().Be(75m);
        ok.Value.CardId.Should().Be(created.CardId);
    }

    [Fact]
    public async Task GetBalance_ReturnsNotFound_WhenCardMissing()
    {
        await using var db = CreateContext();
        var cardService = CreateCardService(db);

        var outcome = await cardService.GetBalance(42);

        outcome.Should().BeOfType<NotFoundOutcome<CardBalanceDto>>();
    }

    [Fact]
    public async Task GetBalance_ReturnsRemainingCredit_WhenNoConversion()
    {
        await using var db = CreateContext();
        var cardService = CreateCardService(db);

        var created = await cardService.Create(new CreateCardRequest { CreditLimit = 200m }, CancellationToken.None);

        var outcome = await cardService.GetBalance(created.CardId);

        var ok = outcome.Should().BeOfType<OkOutcome<CardBalanceDto>>().Subject;
        ok.Value.Balance.Should().Be(200m);
        ok.Value.ExchangeRate.Should().Be(1m);
        ok.Value.CardId.Should().Be(created.CardId);
    }

    [Fact]
    public async Task GetBalance_UsesConversionService_WhenCurrencyProvided()
    {
        await using var db = CreateContext();
        var conversion = Substitute.For<ICurrencyConversionService>();
        var cardService = new CardService(db, conversion, new CreateCardRequestValidator());

        var created = await cardService.Create(new CreateCardRequest { CreditLimit = 100m }, CancellationToken.None);

        conversion.ConvertCurrentAmount(100m, "EUR", null, Arg.Any<CancellationToken>())
            .Returns(new ConvertedCurrency
            {
                OriginalAmount = 100m,
                ExchangeRate = 0.9m,
                Currency = "EUR",
                Country = "EU",
                Amount = 90m,
                ExchangeDate = DateTime.UtcNow,
            });

        var outcome = await cardService.GetBalance(created.CardId, "EUR", null, CancellationToken.None);

        var ok = outcome.Should().BeOfType<OkOutcome<CardBalanceDto>>().Subject;
        ok.Value.Balance.Should().Be(90m);
        await conversion.Received(1).ConvertCurrentAmount(100m, "EUR", null, Arg.Any<CancellationToken>());
    }

    private static CardDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<CardDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new CardDbContext(options);
    }

    private static CardService CreateCardService(CardDbContext db)
    {
        var conversion = Substitute.For<ICurrencyConversionService>();
        return new CardService(db, conversion, new CreateCardRequestValidator());
    }
}
