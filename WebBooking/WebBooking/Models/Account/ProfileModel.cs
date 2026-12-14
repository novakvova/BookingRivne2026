namespace WebBooking.Models.Account;

public class ProfileModel
{
    public long Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? PhoneNumber { get; set; }
    /// <summary>GUID зображення; URL: /images/{Image}_{size}.webp</summary>
    public string? Image { get; set; }
    public DateTime DateCreated { get; set; }
    public IList<string> Roles { get; set; } = [];
}
