using FluentValidation;
using Microsoft.AspNetCore.Identity;
using WebBooking.Data.Entities.Identity;
using WebBooking.Models.Account;
using WebBooking.Security;

namespace WebBooking.Validators.Account;

public class RegisterModelValidator : AbstractValidator<RegisterModel>
{
    private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxImageSizeBytes = 5 * 1024 * 1024; // 5 MB

    public RegisterModelValidator(UserManager<UserEntity> userManager)
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Ім'я обов'язкове")
            .MaximumLength(50).WithMessage("Ім'я занадто довге");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Прізвище обов'язкове")
            .MaximumLength(50).WithMessage("Прізвище занадто довге");

        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop) // до БД звертаємось лише для коректного email
            .NotEmpty().WithMessage("Email обов'язковий")
            .EmailAddress().WithMessage("Некоректний формат email")
            .MaximumLength(256).WithMessage("Email занадто довгий")
            .MustAsync(async (email, _) => await userManager.FindByEmailAsync(email) is null)
                .WithMessage("Дана пошта уже зареєстрована");

        RuleFor(x => x.PhoneNumber)
            .Matches(@"^\+?[0-9]{10,15}$").WithMessage("Некоректний номер телефону")
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));

        RuleFor(x => x.Password).StrongPassword();

        RuleFor(x => x.ConfirmPassword)
            .NotEmpty().WithMessage("Підтвердження пароля обов'язкове")
            .Equal(x => x.Password).WithMessage("Паролі не збігаються");

        RuleFor(x => x.Role)
            .NotEmpty().WithMessage("Оберіть роль")
            .Must(role => Roles.RegisterRoles().Contains(role))
                .WithMessage($"Дозволені ролі: {string.Join(", ", Roles.RegisterRoles())}");

        RuleFor(x => x.ImageFile)
            .Must(HaveValidSize).WithMessage($"Розмір файлу не має перевищувати {MaxImageSizeBytes / 1024 / 1024} МБ")
            .Must(HaveValidExtension).WithMessage($"Дозволені формати: {string.Join(", ", AllowedImageExtensions)}")
            .When(x => x.ImageFile is not null);
    }

    private static bool HaveValidSize(IFormFile? file)
        => file is null || file.Length <= MaxImageSizeBytes;

    private static bool HaveValidExtension(IFormFile? file)
    {
        if (file is null) return true;
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        return AllowedImageExtensions.Contains(extension);
    }
}
