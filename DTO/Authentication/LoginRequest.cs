using System.ComponentModel.DataAnnotations;

namespace NutriPulse.Contracts.Authentication;

public sealed class LoginRequest
{
    [EmailAddress]
    public string? Email { get; init; }

    public string? UserName { get; init; }

    [Required]
    public string Password { get; init; } = string.Empty;
}
