namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// E-posta gönderim servisi contract'ı.
/// </summary>
public interface IEmailService
{
    /// <summary>Şifre sıfırlama e-postası gönderir.</summary>
    Task SendPasswordResetEmailAsync(
        string toEmail,
        string participantNumber,
        string resetLink,
        CancellationToken cancellationToken = default);

    /// <summary>E-posta doğrulama linki gönderir.</summary>
    Task SendEmailVerificationAsync(
        string toEmail,
        string participantNumber,
        string verificationLink,
        string language           = "en",
        CancellationToken cancellationToken = default);
}
