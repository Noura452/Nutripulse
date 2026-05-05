namespace NutriPulse.Services;

public interface IEmailService
{
    Task SendPasswordResetCodeAsync(
        string toEmail,
        string code,
        int expiryMinutes,
        CancellationToken cancellationToken = default);
}
