using System.ComponentModel.DataAnnotations;

namespace NutriPulse.Contracts.Authentication;

public sealed class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;
}
