using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WebBooking.Abstract;
using WebBooking.Data.Entities.Identity;
using WebBooking.Mappers;
using WebBooking.Models.Account;
using WebBooking.Security;
using WebBooking.SMTP;

namespace WebBooking.Concrete;

public class AccountService(IJwtTokenService jwtTokenService,
    IImageService imageService,
    ISmtpService smtpService,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<AccountService> logger,
    AccountMapper mapper,
    UserManager<UserEntity> userManager) : IAccountService
{
    private const string GoogleProvider = "Google";
    private const string GoogleUserInfoUrl = "https://www.googleapis.com/oauth2/v2/userinfo";

    public async Task<string> LoginAsync(LoginModel model)
    {
        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is null || user.IsDeleted)
            return string.Empty;

        if (!await userManager.CheckPasswordAsync(user, model.Password))
            return string.Empty;

        return await jwtTokenService.CreateTokenAsync(user);
    }

    public async Task<string> RegisterAsync(RegisterModel model)
    {
        var user = mapper.ToUserEntity(model);

        if (model.ImageFile != null)
        {
            user.Image = await imageService.SaveOptimizedImageAsync(model.ImageFile);
        }

        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            // Користувача не створено — прибираємо вже збережене фото
            if (!string.IsNullOrEmpty(user.Image))
                await imageService.RemoveImageAsync(user.Image);

            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        // Роль уже перевірена RegisterModelValidator (тільки realtor або client)
        await userManager.AddToRoleAsync(user, model.Role);

        return await jwtTokenService.CreateTokenAsync(user);
    }

    public async Task<string> LoginByGoogleAsync(string token)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await httpClient.GetAsync(GoogleUserInfoUrl);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Google відхилив токен: {Status}", response.StatusCode);
            return string.Empty;
        }

        var json = await response.Content.ReadAsStringAsync();
        var googleUser = JsonSerializer.Deserialize<GoogleAccountModel>(json);
        if (googleUser is null || string.IsNullOrEmpty(googleUser.Email))
            return string.Empty;

        var existingUser = await userManager.FindByEmailAsync(googleUser.Email);
        if (existingUser != null) // Користувач уже є в БД
        {
            if (existingUser.IsDeleted)
                return string.Empty;

            var userLoginGoogle = await userManager.FindByLoginAsync(GoogleProvider, googleUser.GoogleId);
            if (userLoginGoogle == null)
            {
                await userManager.AddLoginAsync(existingUser,
                    new UserLoginInfo(GoogleProvider, googleUser.GoogleId, GoogleProvider));
            }
            return await jwtTokenService.CreateTokenAsync(existingUser);
        }

        var user = mapper.ToUserEntity(googleUser);
        if (!string.IsNullOrEmpty(googleUser.Picture))
            user.Image = await imageService.SaveImageFromUrlAsync(googleUser.Picture);

        var result = await userManager.CreateAsync(user); // Користувач Google — без пароля
        if (!result.Succeeded)
        {
            if (!string.IsNullOrEmpty(user.Image))
                await imageService.RemoveImageAsync(user.Image);

            logger.LogWarning("Не вдалося створити користувача Google {Email}: {Errors}",
                googleUser.Email, string.Join("; ", result.Errors.Select(e => e.Description)));
            return string.Empty;
        }

        await userManager.AddLoginAsync(user,
            new UserLoginInfo(GoogleProvider, googleUser.GoogleId, GoogleProvider));
        // Через Google реєструється клієнт; ріелтором можна стати через звичайну реєстрацію
        await userManager.AddToRoleAsync(user, Roles.Client);

        return await jwtTokenService.CreateTokenAsync(user);
    }

    public async Task<bool> ForgotPasswordAsync(ForgotPasswordModel model)
    {
        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is null || user.IsDeleted)
        {
            // Не повідомляємо клієнту, що такого email немає
            logger.LogWarning("Запит на відновлення пароля для неіснуючого email {Email}", model.Email);
            return true;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        // Токен містить +, /, = — кодуємо в Base64Url, щоб безпечно передати в URL
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

        var clientUrl = configuration["ClientUrl"]?.TrimEnd('/');
        var link = $"{clientUrl}/reset-password?email={Uri.EscapeDataString(user.Email!)}&token={encodedToken}";

        var message = new EmailMessage
        {
            To = user.Email!,
            Subject = "Відновлення пароля",
            Body = $"""
                <p>Вітаємо, {WebUtility.HtmlEncode(user.FirstName)}!</p>
                <p>Ви надіслали запит на відновлення пароля. Щоб встановити новий пароль, перейдіть за посиланням:</p>
                <p><a href="{WebUtility.HtmlEncode(link)}">Відновити пароль</a></p>
                <p>Якщо ви не робили цього запиту, просто проігноруйте лист.</p>
                """
        };

        var sent = await smtpService.SendEmailAsync(message);
        if (!sent)
            logger.LogError("Не вдалося надіслати лист відновлення пароля користувачу {UserId}", user.Id);
        return sent;
    }

    public async Task ResetPasswordAsync(ResetPasswordModel model)
    {
        const string invalidLink = "Посилання для відновлення пароля недійсне або застаріле";

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is null || user.IsDeleted)
            throw new InvalidOperationException(invalidLink);

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token));
        }
        catch (FormatException)
        {
            throw new InvalidOperationException(invalidLink);
        }

        var result = await userManager.ResetPasswordAsync(user, token, model.Password);
        if (!result.Succeeded)
        {
            logger.LogWarning("Відновлення пароля не вдалося для {UserId}: {Errors}",
                user.Id, string.Join("; ", result.Errors.Select(e => e.Code)));

            // Для InvalidToken — зрозуміле повідомлення, решта — як повернув Identity
            throw new InvalidOperationException(result.Errors.Any(e => e.Code == "InvalidToken")
                ? invalidLink
                : string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        logger.LogInformation("Пароль користувача {UserId} змінено через відновлення", user.Id);
    }

    public async Task<ProfileModel?> GetProfileAsync(long userId)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || user.IsDeleted)
            return null;

        var profile = mapper.ToProfileModel(user);
        profile.Roles = await userManager.GetRolesAsync(user);
        return profile;
    }
}
