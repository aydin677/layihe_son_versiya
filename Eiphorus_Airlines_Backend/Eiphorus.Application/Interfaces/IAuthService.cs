using Eiphorus.Application.DTOs.Auth;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Kimlik doğrulama ve kullanıcı yönetimi servis contract'ı.
/// </summary>
public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);

    /// <summary>E-posta adresine reset linki gönderir. Hesap yoksa sessizce döner.</summary>
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);

    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);

    Task<bool> FindByEmailAsync(string email);
    Task<bool> FindByPhoneAsync(string phone);
    Task<bool> FindByDocumentNumberAsync(string documentNumber);

    /// <summary>
    /// Returns the profile of the authenticated user identified by their
    /// ASP.NET Identity user ID (from the JWT sub claim).
    /// Returns null when the user is not found.
    /// </summary>
    Task<UserProfileResponse?> GetCurrentUserAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>E-posta doğrulama linki ile hesabı doğrula.</summary>
    Task<ConfirmEmailResponse> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default);

    /// <summary>Doğrulama e-postasını yeniden gönder.</summary>
    Task ResendVerificationEmailAsync(ResendVerificationRequest request, CancellationToken cancellationToken = default);
}
