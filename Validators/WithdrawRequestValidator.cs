using FluentValidation;
using SimpleBankingAPI_V2.DTOs.Request;

namespace SimpleBankingAPI_V2.Validators;

public class WithdrawRequestValidator : AbstractValidator<WithdrawRequest>
{
    public WithdrawRequestValidator()
    {
        RuleFor(x => x.AccountNumber).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
    }
}
