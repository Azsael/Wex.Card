using FluentAssertions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Wex.Cards.Currencies.Conversion;
using Wex.Cards.Currencies.Conversion.Models;
using Wex.Cards.Domain.Context;
using Wex.Cards.Transactions.Cards;
using Wex.Cards.Transactions.Cards.Models;
using Wex.Cards.Transactions.Ioc;
using Wex.Cards.Transactions.Models;
using Wex.Cards.Transactions.Transactions;
using Wex.Cards.Transactions.Transactions.Models;

namespace Wex.Cards.Transactions.UnitTests.Transactions;

public class TransactionServicesTests
{
    [Fact]
    public async Task RecordPurchase_PersistsAndReturnsDto()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var cards = scope.ServiceProvider.GetRequiredService<ICardService>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var card = await cards.Create(new CreateCardRequest { CreditLimit = 100m }, CancellationToken.None);
        var dto = await transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest
            {
                Amount = 35m,
                TransactionDate = new DateTime(2024, 1, 1),
                Description = "Coffee",
            },
            CancellationToken.None);

        dto.Amount.Should().Be(35m);
        dto.CardId.Should().Be(card.CardId);

        var db = scope.ServiceProvider.GetRequiredService<CardDbContext>();
        var spend = await db.PurchaseTransactions.Where(x => x.CardId == card.CardId).SumAsync(x => x.Amount);
        spend.Should().Be(35m);
    }

    [Fact]
    public async Task RecordPurchase_ThrowsWhenOverCreditLimit()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var cards = scope.ServiceProvider.GetRequiredService<ICardService>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var card = await cards.Create(new CreateCardRequest { CreditLimit = 50m }, CancellationToken.None);

        var act = () => transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest
            {
                Amount = 60m,
                TransactionDate = DateTime.UtcNow,
                Description = "Too much",
            },
            CancellationToken.None);

        (await act.Should().ThrowExactlyAsync<ValidationException>()).Which.Errors
            .Should().Contain(e => e.ErrorMessage == "Transaction would exceed card credit limit.");
    }

    [Fact]
    public async Task RecordPurchase_ThrowsWhenAmountNotPositive()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var cards = scope.ServiceProvider.GetRequiredService<ICardService>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var card = await cards.Create(new CreateCardRequest { CreditLimit = 50m }, CancellationToken.None);

        var act = () => transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest
            {
                Amount = 0m,
                TransactionDate = DateTime.UtcNow,
                Description = "Invalid",
            },
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task RecordPurchase_ThrowsWhenCardMissing()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var act = () => transactions.RecordPurchase(
            9_999_999,
            new RecordPurchaseTransactionRequest
            {
                Amount = 10m,
                TransactionDate = DateTime.UtcNow,
                Description = "Orphan",
            },
            CancellationToken.None);

        (await act.Should().ThrowExactlyAsync<ValidationException>()).Which.Errors
            .Should().Contain(e => e.ErrorMessage == "Card was not found.");
    }

    [Fact]
    public async Task RecordPurchase_ThrowsWhenDescriptionEmpty()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var cards = scope.ServiceProvider.GetRequiredService<ICardService>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var card = await cards.Create(new CreateCardRequest { CreditLimit = 50m }, CancellationToken.None);

        var act = () => transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest
            {
                Amount = 5m,
                TransactionDate = DateTime.UtcNow,
                Description = "",
            },
            CancellationToken.None);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task RecordPurchase_AllowsCumulativeSpendUpToCreditLimit()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var cards = scope.ServiceProvider.GetRequiredService<ICardService>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var card = await cards.Create(new CreateCardRequest { CreditLimit = 100m }, CancellationToken.None);

        await transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest { Amount = 60m, TransactionDate = DateTime.UtcNow, Description = "A" },
            CancellationToken.None);
        await transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest { Amount = 40m, TransactionDate = DateTime.UtcNow, Description = "B" },
            CancellationToken.None);

        var db = scope.ServiceProvider.GetRequiredService<CardDbContext>();
        var spend = await db.PurchaseTransactions.Where(x => x.CardId == card.CardId).SumAsync(x => x.Amount);
        spend.Should().Be(100m);
    }

    [Fact]
    public async Task RecordPurchase_ThrowsWhenSecondPurchaseExceedsRemainingCredit()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var cards = scope.ServiceProvider.GetRequiredService<ICardService>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var card = await cards.Create(new CreateCardRequest { CreditLimit = 100m }, CancellationToken.None);
        await transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest { Amount = 80m, TransactionDate = DateTime.UtcNow, Description = "A" },
            CancellationToken.None);

        var act = () => transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest { Amount = 25m, TransactionDate = DateTime.UtcNow, Description = "B" },
            CancellationToken.None);

        (await act.Should().ThrowExactlyAsync<ValidationException>()).Which.Errors
            .Should().Contain(e => e.ErrorMessage == "Transaction would exceed card credit limit.");
    }

    [Fact]
    public async Task GetTransactions_ReturnsPurchasesForCard()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var cards = scope.ServiceProvider.GetRequiredService<ICardService>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var card = await cards.Create(new CreateCardRequest { CreditLimit = 200m }, CancellationToken.None);
        await transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest { Amount = 10m, TransactionDate = DateTime.UtcNow, Description = "A" },
            CancellationToken.None);
        await transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest { Amount = 15m, TransactionDate = DateTime.UtcNow, Description = "B" },
            CancellationToken.None);

        var list = await transactions.GetTransactions(card.CardId, CancellationToken.None);

        list.Should().HaveCount(2);
        list.Sum(x => x.Amount).Should().Be(25m);
    }

    [Fact]
    public async Task GetTransactions_ExcludesOtherCards()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var cards = scope.ServiceProvider.GetRequiredService<ICardService>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var cardA = await cards.Create(new CreateCardRequest { CreditLimit = 200m }, CancellationToken.None);
        var cardB = await cards.Create(new CreateCardRequest { CreditLimit = 200m }, CancellationToken.None);

        await transactions.RecordPurchase(
            cardA.CardId,
            new RecordPurchaseTransactionRequest { Amount = 11m, TransactionDate = DateTime.UtcNow, Description = "A" },
            CancellationToken.None);
        await transactions.RecordPurchase(
            cardB.CardId,
            new RecordPurchaseTransactionRequest { Amount = 99m, TransactionDate = DateTime.UtcNow, Description = "B" },
            CancellationToken.None);

        var list = await transactions.GetTransactions(cardA.CardId, CancellationToken.None);

        list.Should().ContainSingle();
        list[0].Amount.Should().Be(11m);
    }

    [Fact]
    public async Task GetTransactions_OrdersByTransactionDateDescendingThenId()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var cards = scope.ServiceProvider.GetRequiredService<ICardService>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var card = await cards.Create(new CreateCardRequest { CreditLimit = 200m }, CancellationToken.None);
        var older = new DateTime(2024, 1, 1);
        var newer = new DateTime(2024, 6, 1);

        await transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest { Amount = 1m, TransactionDate = older, Description = "Old" },
            CancellationToken.None);
        await transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest { Amount = 2m, TransactionDate = newer, Description = "New" },
            CancellationToken.None);

        var list = await transactions.GetTransactions(card.CardId, CancellationToken.None);

        list.Should().HaveCount(2);
        list[0].Description.Should().Be("New");
        list[0].TransactionDate.Should().Be(newer);
        list[1].Description.Should().Be("Old");
    }

    [Fact]
    public async Task GetTransaction_ReturnsNotFound_WhenMissing()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var outcome = await transactions.GetTransaction(999_999, null, null, CancellationToken.None);

        outcome.Should().BeOfType<NotFoundOutcome<PurchaseTransactionDto>>();
    }

    [Fact]
    public async Task GetTransaction_ReturnsOk_WhenExists()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var cards = scope.ServiceProvider.GetRequiredService<ICardService>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var card = await cards.Create(new CreateCardRequest { CreditLimit = 100m }, CancellationToken.None);
        var recorded = await transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest { Amount = 22m, TransactionDate = DateTime.UtcNow, Description = "X" },
            CancellationToken.None);

        var outcome = await transactions.GetTransaction(recorded.Id, null, null, CancellationToken.None);

        var ok = outcome.Should().BeOfType<OkOutcome<PurchaseTransactionDto>>().Subject;
        ok.Value.Id.Should().Be(recorded.Id);
        ok.Value.Amount.Should().Be(22m);
        ok.Value.Converted.Should().BeNull();
    }

    [Fact]
    public async Task GetTransaction_ReturnsOk_WithConverted_WhenCurrencyProvided()
    {
        using var provider = BuildProvider(out var conversion);
        using var scope = provider.CreateScope();
        var cards = scope.ServiceProvider.GetRequiredService<ICardService>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var card = await cards.Create(new CreateCardRequest { CreditLimit = 100m }, CancellationToken.None);
        var txDate = new DateTime(2024, 3, 15, 12, 0, 0, DateTimeKind.Utc);
        var recorded = await transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest { Amount = 22m, TransactionDate = txDate, Description = "X" },
            CancellationToken.None);

        conversion.ConvertTransactionAmount(22m, "EUR", null, txDate, Arg.Any<CancellationToken>())
            .Returns(new ConvertedCurrency
            {
                OriginalAmount = 22m,
                ExchangeRate = 0.9m,
                Currency = "EUR",
                Country = "EU",
                Amount = 19.8m,
                ExchangeDate = txDate,
            });

        var outcome = await transactions.GetTransaction(recorded.Id, "EUR", null, CancellationToken.None);

        var ok = outcome.Should().BeOfType<OkOutcome<PurchaseTransactionDto>>().Subject;
        ok.Value.Amount.Should().Be(22m);
        ok.Value.Converted.Should().NotBeNull();
        ok.Value.Converted!.Amount.Should().Be(19.8m);
        ok.Value.Converted.ExchangeRate.Should().Be(0.9m);
        ok.Value.Converted.Currency.Should().Be("EUR");
        ok.Value.Converted.Country.Should().Be("EU");
        await conversion.Received(1).ConvertTransactionAmount(22m, "EUR", null, txDate, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetTransaction_ReturnsBadRequest_WhenConversionFails()
    {
        using var provider = BuildProvider(out var conversion);
        using var scope = provider.CreateScope();
        var cards = scope.ServiceProvider.GetRequiredService<ICardService>();
        var transactions = scope.ServiceProvider.GetRequiredService<ITransactionService>();

        var card = await cards.Create(new CreateCardRequest { CreditLimit = 100m }, CancellationToken.None);
        var recorded = await transactions.RecordPurchase(
            card.CardId,
            new RecordPurchaseTransactionRequest { Amount = 10m, TransactionDate = DateTime.UtcNow, Description = "X" },
            CancellationToken.None);

        conversion.ConvertTransactionAmount(Arg.Any<decimal>(), "GBP", null, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<ConvertedCurrency>(new CurrencyConversionException("No eligible historical rate exists.")));

        var outcome = await transactions.GetTransaction(recorded.Id, "GBP", null, CancellationToken.None);

        var bad = outcome.Should().BeOfType<BadRequestOutcome<PurchaseTransactionDto>>().Subject;
        bad.Message.Should().Be("No eligible historical rate exists.");
    }

    private static ServiceProvider BuildProvider(out ICurrencyConversionService conversion)
    {
        conversion = Substitute.For<ICurrencyConversionService>();
        var services = new ServiceCollection();
        services.AddDbContext<CardDbContext>(options =>
            options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddSingleton(conversion);
        services.AddCardTransactions();

        return services.BuildServiceProvider();
    }

    private static ServiceProvider BuildProvider() => BuildProvider(out _);
}
