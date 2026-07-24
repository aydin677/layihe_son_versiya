using Eiphorus.Domain.Entities;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// JWT token üretim ve doğrulama contract'ı.
/// Application katmanı bu interface üzerinden token üretir,
/// gerçek implementasyon Infrastructure'da yaşar.
/// </summary>
public interface IJwtService
{
    /// <summary>Kullanıcı için access token + refresh token üretir.</summary>
    (string accessToken, DateTime expires, string refreshToken) GenerateTokens(AppUser user);
}
