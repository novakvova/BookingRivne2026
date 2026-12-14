using FluentValidation;

namespace WebBooking.Validators.Account;

/// <summary>Спільні правила складності пароля (реєстрація та відновлення).</summary>
public static class PasswordRules
{
    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule)
        => rule
            .NotEmpty().WithMessage("Пароль обов'язковий")
            .MinimumLength(8).WithMessage("Мінімум 8 символів")
            .MaximumLength(100).WithMessage("Пароль занадто довгий")
            .Matches("[A-Z]").WithMessage("Має містити хоча б одну велику літеру")
            .Matches("[a-z]").WithMessage("Має містити хоча б одну малу літеру")
            .Matches("[0-9]").WithMessage("Має містити хоча б одну цифру")
            .Matches("[^a-zA-Z0-9]").WithMessage("Має містити хоча б один спецсимвол");
}
