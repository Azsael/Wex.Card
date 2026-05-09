using FluentValidation.TestHelper;
using Microsoft.EntityFrameworkCore;
using Wex.Cards.Domain.Constants;
using Wex.Cards.Domain.Context;
using Wex.Cards.Domain.Entities;
using Wex.Cards.Transactions.Transactions.Models;

namespace Wex.Cards.Transactions.UnitTests.Transactions;

public class RecordPurchaseTransactionCommandValidatorTests
{
    private static CardDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<CardDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new CardDbContext(options);
    }

    private static RecordPurchaseTransactionRequest Request(
        decimal amount = 10m,
        string description = "Test",
        DateTime? date = null) =>
        new()
        {
            Amount = amount,
            Description = description,
            TransactionDate = date ?? DateTime.UtcNow,
        };

    private static async Task<long> AddCardAsync(CardDbContext db, decimal creditLimit, decimal priorSpend = 0)
    {
        var card = new Card
        {
            CreditLimit = creditLimit,
            Currency = CurrencyCodes.USD,
        };
        db.Cards.Add(card);
        await db.SaveChangesAsync();

        if (priorSpend != 0)
        {
            db.PurchaseTransactions.Add(new PurchaseTransaction
            {
                CardId = card.Id,
                Amount = priorSpend,
                Currency = CurrencyCodes.USD,
                TransactionDate = DateTime.UtcNow,
                Description = "Prior",
            });
            await db.SaveChangesAsync();
        }

        return card.Id;
    }

    [Fact]
    public async Task Should_have_error_when_Description_is_empty()
    {
        await using var db = CreateDbContext();
        var cardId = await AddCardAsync(db, 100m);
        var validator = new RecordPurchaseTransactionCommandValidator(db);
        var cmd = new RecordPurchaseTransactionCommand(cardId, Request(description: ""));

        var result = await validator.TestValidateAsync(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Request.Description);
    }

    [Fact]
    public async Task Should_have_error_when_Description_exceeds_500_characters()
    {
        await using var db = CreateDbContext();
        var cardId = await AddCardAsync(db, 100m);
        var validator = new RecordPurchaseTransactionCommandValidator(db);
        var cmd = new RecordPurchaseTransactionCommand(cardId, Request(description: new string('x', 501)));

        var result = await validator.TestValidateAsync(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Request.Description);
    }

    [Fact]
    public async Task Should_have_error_when_Amount_is_zero()
    {
        await using var db = CreateDbContext();
        var cardId = await AddCardAsync(db, 100m);
        var validator = new RecordPurchaseTransactionCommandValidator(db);
        var cmd = new RecordPurchaseTransactionCommand(cardId, Request(amount: 0m));

        var result = await validator.TestValidateAsync(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Request.Amount);
    }

    [Fact]
    public async Task Should_have_error_when_Amount_is_negative()
    {
        await using var db = CreateDbContext();
        var cardId = await AddCardAsync(db, 100m);
        var validator = new RecordPurchaseTransactionCommandValidator(db);
        var cmd = new RecordPurchaseTransactionCommand(cardId, Request(amount: -5m));

        var result = await validator.TestValidateAsync(cmd);

        result.ShouldHaveValidationErrorFor(x => x.Request.Amount);
    }

    [Fact]
    public async Task Should_have_error_when_CardId_does_not_exist()
    {
        await using var db = CreateDbContext();
        var validator = new RecordPurchaseTransactionCommandValidator(db);
        var cmd = new RecordPurchaseTransactionCommand(999, Request());

        var result = await validator.TestValidateAsync(cmd);

        result.ShouldHaveValidationErrorFor(x => x.CardId)
            .WithErrorMessage("Card was not found.");
    }

    [Fact]
    public async Task Should_have_error_when_transaction_would_exceed_credit_limit()
    {
        await using var db = CreateDbContext();
        var cardId = await AddCardAsync(db, creditLimit: 50m, priorSpend: 40m);
        var validator = new RecordPurchaseTransactionCommandValidator(db);
        var cmd = new RecordPurchaseTransactionCommand(cardId, Request(amount: 15m));

        var result = await validator.TestValidateAsync(cmd);

        result.ShouldHaveValidationErrorFor(x => x.CardId)
            .WithErrorMessage("Transaction would exceed card credit limit.");
    }

    [Fact]
    public async Task Should_not_have_errors_when_valid()
    {
        await using var db = CreateDbContext();
        var cardId = await AddCardAsync(db, 100m);
        var validator = new RecordPurchaseTransactionCommandValidator(db);
        var cmd = new RecordPurchaseTransactionCommand(cardId, Request(amount: 25m, description: "Coffee"));

        var result = await validator.TestValidateAsync(cmd);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Should_not_have_errors_when_cumulative_spend_reaches_exactly_credit_limit()
    {
        await using var db = CreateDbContext();
        var cardId = await AddCardAsync(db, creditLimit: 100m, priorSpend: 70m);
        var validator = new RecordPurchaseTransactionCommandValidator(db);
        var cmd = new RecordPurchaseTransactionCommand(cardId, Request(amount: 30m));

        var result = await validator.TestValidateAsync(cmd);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task Should_not_have_errors_when_Description_is_exactly_500_characters()
    {
        await using var db = CreateDbContext();
        var cardId = await AddCardAsync(db, 100m);
        var validator = new RecordPurchaseTransactionCommandValidator(db);
        var cmd = new RecordPurchaseTransactionCommand(cardId, Request(description: new string('a', 500)));

        var result = await validator.TestValidateAsync(cmd);

        result.ShouldNotHaveValidationErrorFor(x => x.Request.Description);
    }
}
