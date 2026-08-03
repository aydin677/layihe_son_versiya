using Eiphorus.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace Eiphorus.Domain.Entities;

/// <summary>
/// Uygulama kullanıcısı. ASP.NET Core Identity'den türeyerek genişletilmiş.
/// Giriş için e-posta yerine ParticipantNumber kullanılır.
/// E-posta ve telefon yalnızca kayıt, şifre sıfırlama ve bildirim amaçlıdır.
/// </summary>
public class AppUser : IdentityUser
{
    // IdentityUser'dan gelen alanlar:
    // - Id (string GUID)
    // - Email
    // - PhoneNumber
    // - PasswordHash
    // - UserName (ParticipantNumber olarak kullanılacak)
    // - NormalizedUserName
    // - NormalizedEmail

    /// <summary>
    /// Sistem tarafından otomatik üretilen benzersiz katılımcı numarası.
    /// Login ekranında bu numara ile giriş yapılır.
    /// Örn: EP-20240001
    /// </summary>
    public string ParticipantNumber { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;
    public string LastName  { get; set; } = string.Empty;

    public DateOnly BirthDate { get; set; }

    public Gender Gender { get; set; }

    public DocumentType DocumentType   { get; set; }
    public string       DocumentNumber { get; set; } = string.Empty;
    public DateOnly     ExpiryDate     { get; set; }

    /// <summary>VatandaşlıkVatandaşlık — ISO 3166-1 alpha-2 ülke kodu. Örn: AZ</summary>
    public string CitizenshipCountryCode { get; set; } = string.Empty;

    /// <summary>
    /// Phone country ISO-3166-1 alpha-2 code (e.g. "AZ").
    /// Stored separately so the backend can reconstruct the calling code
    /// and subscriber number when returning the profile to checkout.
    /// </summary>
    public string PhoneCountryCode { get; set; } = string.Empty;

    public int?    CountryId { get; set; }
    public Country? Country  { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Email verification fields
    /// <summary>E-posta doğrulandı mı?</summary>
    public bool EmailConfirmed { get; set; } = false;

    /// <summary>E-posta doğrulama token'ı (GUID)</summary>
    public string? VerificationToken { get; set; }

    /// <summary>Doğrulama token'ının geçerlilik süresi</summary>
    public DateTime? VerificationTokenExpiration { get; set; }

    // Password reset tracking fields
    /// <summary>
    /// Hash of the currently valid password reset token.
    /// Used to track which token is active and detect when it's been used.
    /// </summary>
    public string? PasswordResetTokenHash { get; set; }

    /// <summary>
    /// When the password reset token was generated.
    /// Used to invalidate old tokens when a new one is requested.
    /// </summary>
    public DateTime? PasswordResetTokenCreatedAt { get; set; }

    /// <summary>
    /// Whether the current password reset token has been consumed (single-use).
    /// Set to true when the user successfully opens reset_password.html.
    /// </summary>
    public bool PasswordResetTokenUsed { get; set; } = false;

    // Navigation properties
    public ICollection<Booking>          Bookings          { get; set; } = new List<Booking>();
    public ICollection<RefreshToken>     RefreshTokens     { get; set; } = new List<RefreshToken>();
    public ICollection<ChatConversation> Conversations     { get; set; } = new List<ChatConversation>();
}
