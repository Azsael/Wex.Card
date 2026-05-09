using FluentValidation.TestHelper;
using Wex.Cards.Transactions.Cards.Models;

namespace Wex.Cards.Transactions.UnitTests.Cards;

public class CreateCardRequestValidatorTests
{
    private readonly CreateCardRequestValidator _validator = new();

    [Fact]
    public void Should_have_error_when_CreditLimit_is_zero()
    {
        var model = new CreateCardRequest { CreditLimit = 0m };
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.CreditLimit);
    }

    [Fact]
    public void Should_have_error_when_CreditLimit_is_negative()
    {
        var model = new CreateCardRequest { CreditLimit = -1m };
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.CreditLimit);
    }

    [Fact]
    public void Should_not_have_error_when_CreditLimit_is_positive()
    {
        var model = new CreateCardRequest { CreditLimit = 0.01m };
        var result = _validator.TestValidate(model);
        result.ShouldNotHaveValidationErrorFor(x => x.CreditLimit);
    }
}
