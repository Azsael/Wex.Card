using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Wex.Cards.Transactions.Cards;
using Wex.Cards.Transactions.Cards.Models;
using Wex.Cards.Transactions.Transactions;
using Wex.Cards.Transactions.Transactions.Models;

namespace Wex.Cards.Transactions.Ioc;

public static class TransactionBindings
{
    public static IServiceCollection AddCardTransactions(this IServiceCollection services)
    {
        return services
                .AddScoped<ICardService, CardService>()
                .AddScoped<ITransactionService, TransactionService>()

                .AddScoped<IValidator<CreateCardRequest>, CreateCardRequestValidator>()
                .AddScoped<IValidator<RecordPurchaseTransactionCommand>, RecordPurchaseTransactionCommandValidator>()
            ;
    }
}
