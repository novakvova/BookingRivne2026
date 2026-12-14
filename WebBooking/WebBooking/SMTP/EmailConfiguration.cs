namespace WebBooking.SMTP;

/// <summary>Налаштування SMTP із секції "Smtp" в appsettings.json.</summary>
public class EmailConfiguration
{
    public const string SectionName = "Smtp";

    public string From { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "WebBooking";
    public string SmtpServer { get; set; } = string.Empty;
    public int Port { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
