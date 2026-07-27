using Eiphorus.Application.DTOs.Auth;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Application.Services;

/// <summary>
/// Kimlik doğrulama servis implementasyonu.
/// JWT üretimi IJwtService (Infrastructure) üzerinden yapılır.
/// Login: ParticipantNumber (EP-YYYYxxxx) + Password.
/// </summary>
public class AuthService : IAuthService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IUnitOfWork          _unitOfWork;
    private readonly IJwtService          _jwtService;
    private readonly IEmailService        _emailService;
    private readonly IConfiguration       _config;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<AppUser>  userManager,
        IUnitOfWork           unitOfWork,
        IJwtService           jwtService,
        IEmailService         emailService,
        IConfiguration        config,
        ILogger<AuthService>  logger)
    {
        _userManager  = userManager;
        _unitOfWork   = unitOfWork;
        _jwtService   = jwtService;
        _emailService = emailService;
        _config       = config;
        _logger       = logger;
    }

    // ── Register ─────────────────────────────────────────────
    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
            throw new InvalidOperationException("This email address is already registered.");

        // Document number duplicate check
        var docExists = _userManager.Users
            .Any(u => u.DocumentNumber == request.DocumentNumber.Trim());
        if (docExists)
            throw new InvalidOperationException("An account with this document number already exists.");

        if (!Enum.TryParse<Gender>(request.Gender, ignoreCase: true, out var gender))
            throw new ArgumentException("Invalid gender. Use 'Male' or 'Female'.");

        if (!Enum.TryParse<DocumentType>(request.DocumentType, ignoreCase: true, out var docType))
            throw new ArgumentException("Invalid document type. Use 'Passport' or 'IdCard'.");

        var participantNumber = GenerateParticipantNumber();

        // Generate verification token
        var verificationToken = Guid.NewGuid().ToString("N");

        var user = new AppUser
        {
            UserName                     = participantNumber,
            Email                        = request.Email,
            ParticipantNumber            = participantNumber,
            FirstName                    = request.FirstName.Trim(),
            LastName                     = request.LastName.Trim(),
            BirthDate                    = request.BirthDate,
            Gender                       = gender,
            DocumentType                 = docType,
            DocumentNumber               = request.DocumentNumber.Trim(),
            ExpiryDate                   = request.ExpiryDate,
            CitizenshipCountryCode       = request.Citizenship.ToUpperInvariant(),
            // Store phone as full international number: calling code + national number
            // e.g. "+994" + "501234567" → "+994501234567"
            // If CallingCode is not provided, fall back to legacy behaviour.
            PhoneNumber                  = !string.IsNullOrWhiteSpace(request.CallingCode)
                ? $"{request.CallingCode.Trim()}{request.Phone.Trim()}"
                : $"{request.CountryCode}{request.Phone}",
            CreatedAt                    = DateTime.UtcNow,
            EmailConfirmed               = false,
            VerificationToken            = verificationToken,
            VerificationTokenExpiration  = DateTime.UtcNow.AddHours(24)
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(e => e.Description)));

        await _userManager.AddToRoleAsync(user, "Passenger");

        // Send verification email
        try
        {
            var frontendBase = (_config["Email:FrontendBaseUrl"] ?? "http://127.0.0.1:5500")
                .TrimEnd('/');

            var encodedToken = Uri.EscapeDataString(verificationToken);
            var encodedEmail = Uri.EscapeDataString(user.Email ?? "");

            var verificationLink =
                $"{frontendBase}/pages/auth/confirm_email.html" +
                $"?token={encodedToken}&email={encodedEmail}";

            await _emailService.SendEmailVerificationAsync(
                toEmail:           user.Email!,
                participantNumber: user.ParticipantNumber,
                verificationLink:  verificationLink,
                language:          request.Language ?? "en",
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Register → verification email sent to {Email}", user.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Register → verification email FAILED for {Email}: {Msg}",
                user.Email, ex.Message);
        }

        // Return response WITHOUT tokens (user must verify email first)
        return new AuthResponse
        {
            ParticipantNumber = user.ParticipantNumber,
            FullName          = $"{user.FirstName} {user.LastName}",
            Email             = user.Email ?? string.Empty,
            Token             = string.Empty,
            RefreshToken      = string.Empty,
            ExpiresAt         = DateTime.MinValue
        };
    }

    // ── Login ────────────────────────────────────────────────
    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByNameAsync(request.ParticipantNumber);
        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
            throw new UnauthorizedAccessException("Invalid participant number or password.");

        var (token, expires, refreshToken) = _jwtService.GenerateTokens(user);
        await PersistRefreshTokenAsync(user, refreshToken, cancellationToken);

        return BuildAuthResponse(user, token, refreshToken, expires);
    }

    // ── Refresh Token ────────────────────────────────────────
    public async Task<AuthResponse> RefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        var user = _userManager.Users
            .FirstOrDefault(u => u.RefreshTokens
                .Any(rt => rt.Token == refreshToken && rt.IsActive));

        if (user is null)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var storedToken = user.RefreshTokens.First(rt => rt.Token == refreshToken && rt.IsActive);
        storedToken.IsUsed    = true;
        storedToken.RevokedAt = DateTime.UtcNow;

        var (token, expires, newRefreshToken) = _jwtService.GenerateTokens(user);
        await PersistRefreshTokenAsync(user, newRefreshToken, cancellationToken);

        return BuildAuthResponse(user, token, newRefreshToken, expires);
    }

    // ── Forgot Password ──────────────────────────────────────
    public async Task ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        // Hesap yoksa sessizce dön — varlık bilgisi sızdırılmaz
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            _logger.LogInformation(
                "ForgotPassword: no account for {Email}", request.Email);
            return;
        }

        try
        {
            var rawToken     = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = Uri.EscapeDataString(rawToken);
            var encodedEmail = Uri.EscapeDataString(user.Email ?? "");

            var frontendBase = (_config["Email:FrontendBaseUrl"] ?? "http://127.0.0.1:5500")
                .TrimEnd('/');

            var resetLink =
                $"{frontendBase}/pages/auth/reset_password.html" +
                $"?email={encodedEmail}&token={encodedToken}";

            _logger.LogDebug(
                "ForgotPassword → reset link built for {Email}: {Link}",
                user.Email, resetLink[..Math.Min(80, resetLink.Length)]);

            await _emailService.SendPasswordResetEmailAsync(
                toEmail:           user.Email!,
                participantNumber: user.ParticipantNumber,
                resetLink:         resetLink,
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "ForgotPassword → email dispatch succeeded for {Email}", user.Email);
        }
        catch (Exception ex)
        {
            // E-posta hatası frontend'e 500 olarak yansımasın.
            // Hata ayrıntısı terminal'de görünür.
            _logger.LogError(ex,
                "ForgotPassword → email dispatch FAILED for {Email}: [{Type}] {Msg}",
                user.Email, ex.GetType().Name, ex.Message);
        }
    }

    // ── Reset Password ───────────────────────────────────────
    public async Task ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email)
            ?? throw new KeyNotFoundException("User not found.");

        var result = await _userManager.ResetPasswordAsync(
            user, request.Token, request.NewPassword);

        if (!result.Succeeded)
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    // ── Private ──────────────────────────────────────────────
    private async Task PersistRefreshTokenAsync(
        AppUser user,
        string  refreshTokenValue,
        CancellationToken cancellationToken)
    {
        var expiryDays = int.TryParse(
            _config["Jwt:RefreshTokenExpirationDays"], out var d) ? d : 7;

        foreach (var rt in user.RefreshTokens.Where(t => t.IsActive))
            rt.RevokedAt = DateTime.UtcNow;

        user.RefreshTokens.Add(new RefreshToken
        {
            Token     = refreshTokenValue,
            UserId    = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(expiryDays),
            IsUsed    = false
        });

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static AuthResponse BuildAuthResponse(
        AppUser  user,
        string   token,
        string   refreshToken,
        DateTime expires) => new()
    {
        ParticipantNumber = user.ParticipantNumber,
        FullName          = $"{user.FirstName} {user.LastName}",
        Email             = user.Email ?? string.Empty,
        Token             = token,
        RefreshToken      = refreshToken,
        ExpiresAt         = expires
    };

    private static string GenerateParticipantNumber()
        => $"EP-{DateTime.UtcNow.Year}{Random.Shared.Next(1000, 9999)}";

    // ── Duplicate check helpers ──────────────────────────────
    public async Task<bool> FindByEmailAsync(string email)
        => await _userManager.FindByEmailAsync(email) is not null;

    public async Task<bool> FindByPhoneAsync(string phone)
    {
        // Strip everything that is not a digit from a phone string.
        // "AZ501234567"  → "501234567"   (legacy: ISO prefix stripped)
        // "+994501234567"→ "994501234567" (new format: + stripped)
        static string DigitsOnly(string s)
            => new string(s.Where(char.IsDigit).ToArray());

        var incomingDigits = DigitsOnly(phone);
        if (string.IsNullOrEmpty(incomingDigits)) return false;

        // Pull only non-null PhoneNumbers into memory — EF translates the null filter to SQL.
        var storedPhones = await _userManager.Users
            .Where(u => u.PhoneNumber != null)
            .Select(u => u.PhoneNumber!)
            .ToListAsync();

        // Compare in C# so we can use local functions and suffix logic freely.
        return storedPhones.Any(stored =>
        {
            var storedDigits = DigitsOnly(stored);
            if (string.IsNullOrEmpty(storedDigits)) return false;

            // Case 1: exact digits match
            if (storedDigits == incomingDigits) return true;

            // Case 2: legacy stored "AZ501234567" → "501234567"
            //         incoming  "+994501234567" → "994501234567"
            //         incoming ends with stored
            if (incomingDigits.EndsWith(storedDigits)) return true;

            // Case 3: stored is full international, incoming is national-only
            if (storedDigits.EndsWith(incomingDigits)) return true;

            return false;
        });
    }

    public Task<bool> FindByDocumentNumberAsync(string documentNumber)
    {
        var found = _userManager.Users
            .Any(u => u.DocumentNumber == documentNumber);
        return Task.FromResult(found);
    }

    public async Task<UserProfileResponse?> GetCurrentUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return null;

        return new UserProfileResponse
        {
            ParticipantNumber = user.ParticipantNumber,
            FirstName         = user.FirstName,
            LastName          = user.LastName,
            FullName          = $"{user.FirstName} {user.LastName}",
            Email             = user.Email ?? string.Empty
        };
    }

    // ── Confirm Email ────────────────────────────────────────
    public async Task<ConfirmEmailResponse> ConfirmEmailAsync(
        ConfirmEmailRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            throw new KeyNotFoundException("User not found.");

        // Check if already confirmed — return 400 so frontend treats it as invalid/used token
        if (user.EmailConfirmed)
        {
            throw new InvalidOperationException("This verification link has already been used. Your account is already verified.");
        }

        // Validate token
        if (string.IsNullOrEmpty(user.VerificationToken) || 
            user.VerificationToken != request.Token)
        {
            throw new InvalidOperationException("Invalid verification token.");
        }

        // Check expiration
        if (user.VerificationTokenExpiration < DateTime.UtcNow)
        {
            throw new InvalidOperationException("Verification token has expired. Please request a new one.");
        }

        // Mark email as confirmed
        user.EmailConfirmed = true;
        user.VerificationToken = null;
        user.VerificationTokenExpiration = null;
        user.UpdatedAt = DateTime.UtcNow;

        await _userManager.UpdateAsync(user);

        _logger.LogInformation(
            "ConfirmEmail → email verified for {Email}", user.Email);

        // If from Select Flight flow, return auth tokens for auto-login
        if (request.FromSelectFlight)
        {
            var (token, expires, refreshToken) = _jwtService.GenerateTokens(user);
            await PersistRefreshTokenAsync(user, refreshToken, cancellationToken);

            return new ConfirmEmailResponse
            {
                Success = true,
                Message = "Email verified successfully. You are now logged in.",
                AuthData = BuildAuthResponse(user, token, refreshToken, expires)
            };
        }

        // Normal registration: no auto-login
        return new ConfirmEmailResponse
        {
            Success = true,
            Message = "Email verified successfully. You can now log in."
        };
    }

    // ── Resend Verification Email ────────────────────────────
    public async Task ResendVerificationEmailAsync(
        ResendVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            // Don't reveal account existence
            _logger.LogInformation(
                "ResendVerification: no account for {Email}", request.Email);
            return;
        }

        // Check if already verified
        if (user.EmailConfirmed)
        {
            _logger.LogInformation(
                "ResendVerification: email already verified for {Email}", user.Email);
            return;
        }

        // Generate new token
        var verificationToken = Guid.NewGuid().ToString("N");
        user.VerificationToken = verificationToken;
        user.VerificationTokenExpiration = DateTime.UtcNow.AddHours(24);
        user.UpdatedAt = DateTime.UtcNow;

        await _userManager.UpdateAsync(user);

        // Send verification email
        try
        {
            var frontendBase = (_config["Email:FrontendBaseUrl"] ?? "http://127.0.0.1:5500")
                .TrimEnd('/');

            var encodedToken = Uri.EscapeDataString(verificationToken);
            var encodedEmail = Uri.EscapeDataString(user.Email ?? "");

            var verificationLink =
                $"{frontendBase}/pages/auth/confirm_email.html" +
                $"?token={encodedToken}&email={encodedEmail}";

            await _emailService.SendEmailVerificationAsync(
                toEmail:           user.Email!,
                participantNumber: user.ParticipantNumber,
                verificationLink:  verificationLink,
                language:          "en",
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "ResendVerification → email sent to {Email}", user.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "ResendVerification → email FAILED for {Email}: {Msg}",
                user.Email, ex.Message);
        }
    }
}
