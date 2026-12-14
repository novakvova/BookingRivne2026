using WebBooking.SMTP;

namespace WebBooking.Abstract;

public interface ISmtpService
{
    Task<bool> SendEmailAsync(EmailMessage message);
}
