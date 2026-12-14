using FluentValidation;
using WebBooking.Models.Account;

namespace WebBooking.Validators.Account;

public class ForgotPasswordModelValidator : AbstractValidator<ForgotPasswordModel>
{
    public ForgotPasswordModelValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email обов'язковий")
            .EmailAddress().WithMessage("Некоректний формат email")
            .MaximumLength(256).WithMessage("Email занадто довгий");
    }
}
