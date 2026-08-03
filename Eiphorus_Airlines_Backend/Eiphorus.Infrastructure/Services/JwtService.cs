using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Eiphorus.Infrastructure.Services;

/// <summary>
/// JWT token üretim servisi. Infrastructure katmanında yaşar.
/// </summary>
public class JwtService : IJwtService
{
    private readonly IConfiguration _config;

    public JwtService(IConfiguration config)
    {
        _config = config;
    }

    public (string accessToken, DateTime expires, string refreshToken) GenerateTokens(AppUser user)
    {
        var jwtSection = _config.GetSection("Jwt");
        var secret     = jwtSection["Secret"]
            ?? throw new InvalidOperationException("JWT Secret not configured.");

        var key      = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds    = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiryM  = int.TryParse(jwtSection["AccessTokenExpirationMinutes"], out var m) ? m : 60;
        var expires  = DateTime.UtcNow.AddMinutes(expiryM);

        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub,   user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.Jti,   Guid.NewGuid().ToString()),
            new Claim("participantNumber",            user.ParticipantNumber),
            new Claim("fullName",                     $"{user.FirstName} {user.LastName}")
        };

        // Add role claim - check if user is admin
        if (user.ParticipantNumber == "EP-11111111" || user.Email == "eiphorus.airlines@gmail.com")
        {
            claims.Add(new Claim(ClaimTypes.Role, "Admin"));
        }
        else
        {
            claims.Add(new Claim(ClaimTypes.Role, "Passenger"));
        }

        var jwt = new JwtSecurityToken(
            issuer:             jwtSection["Issuer"],
            audience:           jwtSection["Audience"],
            claims:             claims,
            notBefore:          DateTime.UtcNow,
            expires:            expires,
            signingCredentials: creds
        );

        var accessToken  = new JwtSecurityTokenHandler().WriteToken(jwt);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        return (accessToken, expires, refreshToken);
    }
}
