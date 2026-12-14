namespace WebBooking.Models.Account;

public class RegisterModel
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
    /// <summary>Роль користувача: realtor або client.</summary>
    public string Role { get; set; } = string.Empty;
    public IFormFile? ImageFile { get; set; } = null;
}
