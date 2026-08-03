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

    /// <summary>
    /// Validates that a password reset token is current and unused.
    /// Marks the token as consumed (single-use) when the user lands on reset_password.html.
    /// Returns false if token is invalid, expired, or already used.
    /// </summary>
    Task<bool> ValidatePasswordResetTokenAsync(string email, string token, CancellationToken cancellationToken = default);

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

    /// <summary>
    /// Changes the authenticated user's password.
    /// Verifies current password before allowing the change.
    /// </summary>
    Task ChangePasswordAsync(string userId, string currentPassword, string newPassword, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies if the provided password matches the user's current password.
    /// Used for real-time validation without changing the password.
    /// </summary>
    Task<bool> VerifyPasswordAsync(string userId, string password, CancellationToken cancellationToken = default);

    /// <summary>
    /// Permanently deletes the user account and all related data EXCEPT checked-in bookings.
    /// - Deletes Waiting/Cancelled bookings and their children (BookingExtras, PaymentTransactions, SeatReservations)
    /// - Keeps CheckedIn bookings but anonymizes them (sets UserId to null, clears PassengerFullName)
    /// - Deletes the User record from AspNetUsers
    /// </summary>
    Task DeleteAccountAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Doğrulama e-postasını yeniden gönder.</summary>
    Task ResendVerificationEmailAsync(ResendVerificationRequest request, CancellationToken cancellationToken = default);
}
