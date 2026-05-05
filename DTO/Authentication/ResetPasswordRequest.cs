using System.ComponentModel.DataAnnotations;

namespace NutriPulse.Contracts.Authentication;

public sealed class ResetPasswordRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required]
    [RegularExpression(@"^(\d{4}|\d{6})$", ErrorMessage = "Code must be 4 or 6 digits.")]
    public string Code { get; init; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string NewPassword { get; init; } = string.Empty;

    [Required]
    [Compare(nameof(NewPassword))]
    public string ConfirmNewPassword { get; init; } = string.Empty;
}
