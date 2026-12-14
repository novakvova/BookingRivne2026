using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;
using WebBooking.Abstract;
using WebBooking.SMTP;

namespace WebBooking.Concrete;

public class SmtpService(IOptions<EmailConfiguration> options,
    ILogger<SmtpService> logger) : ISmtpService
{
    private readonly EmailConfiguration config = options.Value;

    public async Task<bool> SendEmailAsync(EmailMessage message)
    {
        var emailMessage = new MimeMessage();
        emailMessage.From.Add(new MailboxAddress(config.DisplayName, config.From));
        emailMessage.To.Add(new MailboxAddress(message.To, message.To));
        emailMessage.Subject = message.Subject;
        emailMessage.Body = new TextPart("html") { Text = message.Body };

        using var client = new SmtpClient();
        try
        {
            await client.ConnectAsync(config.SmtpServer, config.Port, true);
            await client.AuthenticateAsync(config.UserName, config.Password);
            // MailKit 5: SendAsync приймає ISendRequest, а не MimeMessage
            await client.SendAsync(new SmtpSendRequest(emailMessage));
            await client.DisconnectAsync(true);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Помилка надсилання email на {To}", message.To);
            return false;
        }
    }
}
