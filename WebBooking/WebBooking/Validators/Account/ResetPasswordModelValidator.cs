using FluentValidation;
using WebBooking.Models.Account;

namespace WebBooking.Validators.Account;

public class ResetPasswordModelValidator : AbstractValidator<ResetPasswordModel>
{
    public ResetPasswordModelValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email обов'язковий")
            .EmailAddress().WithMessage("Некоректний формат email");

        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Токен обов'язковий");

        // Ті самі правила, що й при реєстрації
        RuleFor(x => x.Password).StrongPassword();

        RuleFor(x => x.ConfirmPassword)
            .NotEmpty().WithMessage("Підтвердження пароля обов'язкове")
            .Equal(x => x.Password).WithMessage("Паролі не збігаються");
    }
}
