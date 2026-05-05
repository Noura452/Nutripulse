using Microsoft.AspNetCore.Identity;

namespace NutriPulse.Models;

public sealed class ApplicationUser : IdentityUser
{
    public int Age { get; set; }
    public string? PasswordResetCode { get; set; }
    public DateTime? PasswordResetCodeExpiresAtUtc { get; set; }
}
