using FluentValidation;
using SimpleBankingAPI_V2.DTOs.Request;

namespace SimpleBankingAPI_V2.Validators;

public class TransferRequestValidator : AbstractValidator<TransferRequest>
{
    public TransferRequestValidator()
    {
        RuleFor(x => x.SenderAccountNumber).NotEmpty();
        RuleFor(x => x.ReceiverAccountNumber).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Naration).NotNull();
    }
}
