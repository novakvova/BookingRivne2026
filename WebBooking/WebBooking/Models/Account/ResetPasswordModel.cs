namespace WebBooking.Models.Account;

public class ResetPasswordModel
{
    public string Email { get; set; } = string.Empty;
    /// <summary>Токен з посилання в листі (Base64Url).</summary>
    public string Token { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}
