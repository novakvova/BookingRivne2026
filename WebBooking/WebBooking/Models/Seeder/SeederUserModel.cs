namespace WebBooking.Models.Seeder;

/// <summary>Користувач з JsonData/users.json для початкового заповнення БД.</summary>
public class SeederUserModel
{
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    /// <summary>URL фото; завантажується і зберігається через ImageService.</summary>
    public string ImagePath { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
}
