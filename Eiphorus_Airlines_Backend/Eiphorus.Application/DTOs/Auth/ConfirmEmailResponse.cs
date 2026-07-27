namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// E-posta doğrulama yanıtı.
/// </summary>
public class ConfirmEmailResponse
{
    /// <summary>İşlem başarılı mı?</summary>
    public bool Success { get; set; }

    /// <summary>Mesaj</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Select Flight akışından geliyorsa JWT token dönülür.
    /// Böylece frontend otomatik login yapabilir.
    /// </summary>
    public AuthResponse? AuthData { get; set; }
}
