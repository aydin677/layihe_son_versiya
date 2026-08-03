using Eiphorus.Application.DTOs.Auth;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Kullanıcı kimlik doğrulama işlemleri.
/// Login: ParticipantNumber + Password (e-posta ile giriş yapılamaz).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Returns the authenticated user's profile (name as on document).
    /// Requires a valid Bearer JWT token.
    /// GET /api/auth/me
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMe(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var profile = await _authService.GetCurrentUserAsync(userId, cancellationToken);
        if (profile is null)
            return NotFound();

        return Ok(profile);
    }

    /// <summary>
    /// Yeni kullanıcı kaydı.
    /// Başarılı kayıt sonrası ParticipantNumber sistem tarafından atanır.
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Register), result);
    }

    /// <summary>
    /// Kullanıcı girişi. ParticipantNumber ile yapılır.
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Şifremi unuttum.
    /// E-posta adresine sıfırlama linki gönderilir.
    /// Hesap var/yok bilgisi sızdırılmaz — her iki durumda da aynı mesaj döner.
    /// </summary>
    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await _authService.ForgotPasswordAsync(request, cancellationToken);

        // Hesabın var olup olmadığını açıklamadan her durumda aynı yanıt
        return Ok(new { message = "If this email is registered, a reset link has been sent." });
    }

    /// <summary>
    /// Şifre sıfırlama — token ve yeni şifre ile gerçekleştirilir.
    /// </summary>
    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await _authService.ResetPasswordAsync(request, cancellationToken);
        return Ok(new { message = "Password has been reset successfully." });
    }

    /// <summary>
    /// Validates a password reset token and marks it as used (single-use behavior).
    /// Called when the user lands on reset_password.html.
    /// POST /api/auth/validate-reset-token
    /// </summary>
    [HttpPost("validate-reset-token")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ValidateResetToken(
        [FromBody] ValidateResetTokenRequest request,
        CancellationToken cancellationToken)
    {
        var isValid = await _authService.ValidatePasswordResetTokenAsync(
            request.Email, request.Token, cancellationToken);

        if (!isValid)
        {
            return BadRequest(new { 
                message = "Invalid or expired reset link.",
                isValid = false 
            });
        }

        return Ok(new { 
            message = "Token is valid.",
            isValid = true 
        });
    }

    /// <summary>
    /// E-posta kullanımda mı kontrol eder (kayıt formu duplicate check).
    /// GET /api/auth/check-email?email=...
    /// </summary>
    [HttpGet("check-email")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckEmail(
        [FromQuery] string email,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Ok(new { taken = false });

        var user = await _authService.FindByEmailAsync(email.Trim().ToLowerInvariant());
        return Ok(new { taken = user });
    }

    /// <summary>
    /// Telefon numarası kullanımda mı kontrol eder.
    /// GET /api/auth/check-phone?phone=...
    /// </summary>
    [HttpGet("check-phone")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckPhone(
        [FromQuery] string phone,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return Ok(new { taken = false });

        var user = await _authService.FindByPhoneAsync(phone.Trim());
        return Ok(new { taken = user });
    }

    /// <summary>
    /// Belge numarası kullanımda mı kontrol eder.
    /// GET /api/auth/check-document?number=...
    /// </summary>
    [HttpGet("check-document")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckDocument(
        [FromQuery] string number,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(number))
            return Ok(new { taken = false });

        var user = await _authService.FindByDocumentNumberAsync(number.Trim());
        return Ok(new { taken = user });
    }

    /// <summary>
    /// Access token yenile — refresh token ile çalışır.
    /// POST /api/auth/refresh
    /// </summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RefreshTokenAsync(request.RefreshToken, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// E-posta doğrulama.
    /// Kullanıcı e-postadaki linke tıkladığında bu endpoint çağrılır.
    /// POST /api/auth/confirm-email
    /// </summary>
    [HttpPost("confirm-email")]
    [ProducesResponseType(typeof(ConfirmEmailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmEmail(
        [FromBody] ConfirmEmailRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.ConfirmEmailAsync(request, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Doğrulama e-postasını yeniden gönder.
    /// POST /api/auth/resend-verification
    /// </summary>
    [HttpPost("resend-verification")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResendVerification(
        [FromBody] ResendVerificationRequest request,
        CancellationToken cancellationToken)
    {
        await _authService.ResendVerificationEmailAsync(request, cancellationToken);
        return Ok(new { message = "If this email is registered and not verified, a verification link has been sent." });
    }

    // ══════════════════════════════════════════════════════════════════
    // VERIFY PASSWORD (Real-time validation)
    // ══════════════════════════════════════════════════════════════════

    /// <summary>
    /// Verifies if the provided password matches the user's current password.
    /// POST /api/auth/verify-password
    /// </summary>
    [HttpPost("verify-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> VerifyPassword(
        [FromBody] VerifyPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var isValid = await _authService.VerifyPasswordAsync(userId, request.Password, cancellationToken);
        return Ok(new { valid = isValid });
    }

    // ══════════════════════════════════════════════════════════════════
    // CHANGE PASSWORD
    // ══════════════════════════════════════════════════════════════════

    /// <summary>
    /// Change the authenticated user's password.
    /// POST /api/auth/change-password
    /// </summary>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        await _authService.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword, cancellationToken);
        return Ok(new { message = "Password changed successfully." });
    }

    // ══════════════════════════════════════════════════════════════════
    // DELETE ACCOUNT
    // ══════════════════════════════════════════════════════════════════

    /// <summary>
    /// Permanently delete the authenticated user's account.
    /// Deletes all Waiting/Cancelled bookings; anonymizes CheckedIn bookings.
    /// DELETE /api/auth/delete-account
    /// </summary>
    [HttpDelete("delete-account")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DeleteAccount(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        await _authService.DeleteAccountAsync(userId, cancellationToken);
        return Ok(new { message = "Account deleted successfully." });
    }
}
