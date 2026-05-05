using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using NutriPulse.Constants;
using NutriPulse.Models;
using NutriPulse.Services;
using AuthenticationResponse = NutriPulse.Contracts.Authentication.AuthenticationResponse;
using ForgotPasswordRequest = NutriPulse.Contracts.Authentication.ForgotPasswordRequest;
using LoginRequest = NutriPulse.Contracts.Authentication.LoginRequest;
using RegisterRequest = NutriPulse.Contracts.Authentication.RegisterRequest;
using ResetPasswordRequest = NutriPulse.Contracts.Authentication.ResetPasswordRequest;

namespace NutriPulse.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthenticationController : ControllerBase
{
    private const string JwtKey = "THIS_IS_A_DEMO_JWT_SECRET_KEY_CHANGE_ME_1234567890";
    private const string JwtIssuer = "NutriPulse.Api";
    private const string JwtAudience = "NutriPulse.Client";
    private const int JwtExpiryMinutes = 300000;
    private const int PasswordResetCodeLength = 6;
    private const int PasswordResetCodeExpiryMinutes = 10;
    private const string PasswordResetRequestMessage = "If an account with that email exists, the password reset flow has been started.";
    private const string PasswordResetCompletedMessage = "Password has been reset successfully.";
    private const string InvalidPasswordResetCodeMessage = "Invalid or expired reset code.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailService _emailService;

    public AuthenticationController(
        UserManager<ApplicationUser> userManager,
        IEmailService emailService)
    {
        _userManager = userManager;
        _emailService = emailService;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<AuthenticationResponse>> Register(RegisterRequest request)
    {
        var existingEmailUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingEmailUser is not null)
        {
            return Conflict(new { Message = "Email is already registered." });
        }

        var existingUserNameUser = await _userManager.FindByNameAsync(request.UserName);
        if (existingUserNameUser is not null)
        {
            return Conflict(new { Message = "Username is already taken." });
        }

        var user = new ApplicationUser
        {
            UserName = request.UserName,
            Email = request.Email,
            Age = request.Age
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return BadRequest(new
            {
                Errors = createResult.Errors.Select(error => error.Description)
            });
        }

        var assignRoleResult = await _userManager.AddToRoleAsync(user, AppRoles.User);
        if (!assignRoleResult.Succeeded)
        {
            return BadRequest(new
            {
                Errors = assignRoleResult.Errors.Select(error => error.Description)
            });
        }

        var registerRoles = await _userManager.GetRolesAsync(user);
        var (registerToken, registerExpiresAtUtc) = CreateJwtToken(user, registerRoles);

        return Ok(new AuthenticationResponse
        {
            Token = registerToken,
            ExpiresAtUtc = registerExpiresAtUtc,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            Roles = registerRoles
        });
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthenticationResponse>> Login(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) && string.IsNullOrWhiteSpace(request.UserName))
        {
            return BadRequest(new { Message = "Email or username is required." });
        }

        ApplicationUser? user;
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            user = await _userManager.FindByEmailAsync(request.Email);
        }
        else
        {
            user = await _userManager.FindByNameAsync(request.UserName!);
        }

        if (user is null)
        {
            return Unauthorized(new { Message = "Invalid username/email or password." });
        }

        var validPassword = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!validPassword)
        {
            return Unauthorized(new { Message = "Invalid username/email or password." });
        }

        var loginRoles = await _userManager.GetRolesAsync(user);
        var (loginToken, loginExpiresAtUtc) = CreateJwtToken(user, loginRoles);

        return Ok(new AuthenticationResponse
        {
            Token = loginToken,
            ExpiresAtUtc = loginExpiresAtUtc,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            Roles = loginRoles
        });
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return Ok(new { Message = PasswordResetRequestMessage });
        }

        var resetCode = GenerateNumericCode(PasswordResetCodeLength);
        user.PasswordResetCode = resetCode;
        user.PasswordResetCodeExpiresAtUtc = DateTime.UtcNow.AddMinutes(PasswordResetCodeExpiryMinutes);

        var updateUserResult = await _userManager.UpdateAsync(user);
        if (!updateUserResult.Succeeded)
        {
            return BadRequest(new
            {
                Errors = updateUserResult.Errors.Select(error => error.Description)
            });
        }

        await _emailService.SendPasswordResetCodeAsync(
            user.Email!,
            resetCode,
            PasswordResetCodeExpiryMinutes,
            HttpContext.RequestAborted);

        return Ok(new { Message = PasswordResetRequestMessage });
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<ActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return BadRequest(new { Message = InvalidPasswordResetCodeMessage });
        }

        var isCodeExpired = user.PasswordResetCodeExpiresAtUtc is null || user.PasswordResetCodeExpiresAtUtc <= DateTime.UtcNow;
        var isCodeInvalid = string.IsNullOrWhiteSpace(user.PasswordResetCode) ||
                            !string.Equals(user.PasswordResetCode, request.Code.Trim(), StringComparison.Ordinal);

        if (isCodeExpired || isCodeInvalid)
        {
            return BadRequest(new { Message = InvalidPasswordResetCodeMessage });
        }

        var passwordResetToken = await _userManager.GeneratePasswordResetTokenAsync(user);

        var resetResult = await _userManager.ResetPasswordAsync(
            user,
            passwordResetToken,
            request.NewPassword);

        if (!resetResult.Succeeded)
        {
            return BadRequest(new
            {
                Errors = resetResult.Errors.Select(error => error.Description)
            });
        }

        user.PasswordResetCode = null;
        user.PasswordResetCodeExpiresAtUtc = null;

        var clearCodeResult = await _userManager.UpdateAsync(user);
        if (!clearCodeResult.Succeeded)
        {
            return BadRequest(new
            {
                Errors = clearCodeResult.Errors.Select(error => error.Description)
            });
        }

        return Ok(new { Message = PasswordResetCompletedMessage });
    }

    private static string GenerateNumericCode(int length)
    {
        var codeChars = new char[length];

        for (var index = 0; index < length; index++)
        {
            codeChars[index] = (char)('0' + RandomNumberGenerator.GetInt32(0, 10));
        }

        return new string(codeChars);
    }

    private static (string Token, DateTime ExpiresAtUtc) CreateJwtToken(ApplicationUser user, IEnumerable<string> roles)
    {
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(JwtExpiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.UniqueName, user.UserName ?? string.Empty),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? string.Empty)
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: JwtIssuer,
            audience: JwtAudience,
            claims: claims,
            expires: expiresAtUtc,
            signingCredentials: signingCredentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
    }
}
