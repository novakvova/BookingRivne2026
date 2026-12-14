using WebBooking.Models.Account;

namespace WebBooking.Abstract;

public interface IAccountService
{
    /// <summary>JWT-токен або порожній рядок, якщо email/пароль невірні чи користувача заблоковано.</summary>
    Task<string> LoginAsync(LoginModel model);

    /// <summary>
    /// Реєструє користувача з обраною роллю (realtor/client) і повертає JWT-токен.
    /// Кидає <see cref="InvalidOperationException"/>, якщо Identity не створив користувача.
    /// </summary>
    Task<string> RegisterAsync(RegisterModel model);

    /// <summary>
    /// Вхід через Google (access token з клієнта). Новий користувач отримує роль client.
    /// Повертає порожній рядок, якщо Google не підтвердив токен.
    /// </summary>
    Task<string> LoginByGoogleAsync(string token);

    /// <summary>
    /// Надсилає лист із посиланням для скидання пароля.
    /// Повертає false лише якщо лист не вдалося надіслати; для неіснуючого email теж true,
    /// щоб не розкривати, які адреси зареєстровані.
    /// </summary>
    Task<bool> ForgotPasswordAsync(ForgotPasswordModel model);

    /// <summary>
    /// Встановлює новий пароль за токеном з листа.
    /// Кидає <see cref="InvalidOperationException"/>, якщо токен/email недійсні або Identity відхилив пароль.
    /// </summary>
    Task ResetPasswordAsync(ResetPasswordModel model);

    /// <summary>Профіль користувача або null, якщо його не знайдено чи видалено.</summary>
    Task<ProfileModel?> GetProfileAsync(long userId);
}
