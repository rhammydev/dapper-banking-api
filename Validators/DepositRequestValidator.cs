using FluentValidation;
using SimpleBankingAPI_V2.DTOs.Request;

namespace SimpleBankingAPI_V2.Validators;

public class DepositRequestValidator : AbstractValidator<DepositRequest>
{
    public DepositRequestValidator()
    {
        RuleFor(x => x.AccountNumber).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Naration).NotNull();
    }
}
