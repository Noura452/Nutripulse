using System.Net;
using System.Net.Mail;

namespace NutriPulse.Services;

public sealed class SmtpEmailService : IEmailService
{
    // SMTP server host from your email provider docs/dashboard (example: smtp.gmail.com, smtp.office365.com).
    private const string SmtpHost = "";
    // SMTP port from your provider docs. 587 is standard for STARTTLS.
    private const int SmtpPort = 587;
    // SMTP username from your provider account (often the sender email, sometimes a dedicated SMTP user).
    private const string SmtpUserName = "";
    // SMTP password from your provider (usually an app password or SMTP/API key, not your normal login password).
    private const string SmtpPassword = "";
    // Verified sender email address from your provider dashboard (must be allowed to send).
    private const string FromAddress = "";
    // Friendly sender name shown to users in their inbox.
    private const string FromName = "NutriPulse";
    // Keep true for secure TLS/SSL SMTP connections unless your provider explicitly says otherwise.
    private const bool EnableSsl = true;


    public async Task SendPasswordResetCodeAsync(
        string toEmail,
        string code,
        int expiryMinutes,
        CancellationToken cancellationToken = default)
    {
        ValidateEmailSettings();

        using var message = new MailMessage
        {
            From = new MailAddress(FromAddress, FromName),
            Subject = "NutriPulse password reset code",
            Body = $"""
                We received a request to reset your NutriPulse password.

                Your verification code is: {code}

                This code expires in {expiryMinutes} minutes.
                If you did not request a password reset, please ignore this email.
                """,
            IsBodyHtml = false
        };

        message.To.Add(new MailAddress(toEmail));

        using var smtpClient = new SmtpClient(SmtpHost, SmtpPort)
        {
            EnableSsl = EnableSsl,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(SmtpUserName, SmtpPassword)
        };

        await smtpClient.SendMailAsync(message, cancellationToken);
    }


    private void ValidateEmailSettings()
    {
        if (string.IsNullOrWhiteSpace(SmtpHost) ||
            string.IsNullOrWhiteSpace(SmtpUserName) ||
            string.IsNullOrWhiteSpace(SmtpPassword) ||
            string.IsNullOrWhiteSpace(FromAddress))
        {
            throw new InvalidOperationException("Email settings are not configured in SmtpEmailService.");
        }
    }
}
