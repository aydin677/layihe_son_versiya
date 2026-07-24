namespace Eiphorus.Domain.Entities;

/// <summary>
/// JWT Refresh Token. Access token süresi dolduğunda yeni token almak için kullanılır.
/// Her kullanıcı için birden fazla aktif refresh token olabilir (farklı cihazlar).
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }

    public string Token { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;
    public AppUser User { get; set; } = null!;

    public DateTime ExpiresAt  { get; set; }
    public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;
    public DateTime? RevokedAt { get; set; }

    /// <summary>Token tek kullanımlık — kullanıldıktan sonra yeni token üretilir.</summary>
    public bool IsUsed { get; set; } = false;

    public bool IsRevoked => RevokedAt.HasValue;
    public bool IsActive  => !IsRevoked && !IsUsed && DateTime.UtcNow < ExpiresAt;
}
