using FluentValidation;

namespace Wex.Cards.Transactions.Cards.Models;

public sealed class CreateCardRequestValidator : AbstractValidator<CreateCardRequest>
{
    public CreateCardRequestValidator()
    {
        RuleFor(x => x.CreditLimit)
            .GreaterThan(0);
    }
}
