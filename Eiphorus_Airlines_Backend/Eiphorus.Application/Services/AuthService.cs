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
    private readonly UserManager<AppUser>  _userManager;
    private readonly IUnitOfWork           _unitOfWork;
    private readonly IJwtService           _jwtService;
    private readonly IEmailService         _emailService;
    private readonly IConfiguration        _config;
    private readonly ILogger<AuthService>  _logger;
    private readonly IBookingRepository    _bookingRepository;
    private readonly ISeatRepository       _seatRepository;
    private readonly IRepository<SeatReservation> _seatReservationRepository;
    private readonly IRepository<BookingExtra> _bookingExtraRepository;
    private readonly IRepository<SeatHold> _seatHoldRepository;
    private readonly IPaymentTransactionRepository _paymentTransactionRepository;

    // ── Static ISO-3166 alpha-2 → E.164 calling code map ──────────────
    // Mirrors the phone_code values in countries.json so GetCurrentUserAsync
    // can reconstruct the exact calling code from the stored PhoneCountryCode
    // without parsing the stored PhoneNumber heuristically.
    // Keep in sync with countries.json when new countries are added.
    private static readonly Dictionary<string, string> _isoToCallingCode =
        new(StringComparer.OrdinalIgnoreCase)
    {
        ["AF"]="+93",  ["AL"]="+355",["DZ"]="+213",["AD"]="+376",["AO"]="+244",
        ["AG"]="+1-268",["AR"]="+54", ["AM"]="+374",["AU"]="+61", ["AT"]="+43",
        ["AZ"]="+994", ["BS"]="+1-242",["BH"]="+973",["BD"]="+880",["BB"]="+1-246",
        ["BY"]="+375", ["BE"]="+32",  ["BZ"]="+501",["BJ"]="+229",["BT"]="+975",
        ["BO"]="+591", ["BA"]="+387", ["BW"]="+267",["BR"]="+55", ["BN"]="+673",
        ["BG"]="+359", ["BF"]="+226", ["BI"]="+257",["CV"]="+238",["KH"]="+855",
        ["CM"]="+237", ["CA"]="+1",   ["CF"]="+236",["TD"]="+235",["CL"]="+56",
        ["CN"]="+86",  ["CO"]="+57",  ["KM"]="+269",["CG"]="+242",["CD"]="+243",
        ["CR"]="+506", ["CI"]="+225", ["HR"]="+385",["CU"]="+53", ["CY"]="+357",
        ["CZ"]="+420", ["DK"]="+45",  ["DJ"]="+253",["DM"]="+1-767",["DO"]="+1-809",
        ["EC"]="+593", ["EG"]="+20",  ["SV"]="+503",["GQ"]="+240",["ER"]="+291",
        ["EE"]="+372", ["SZ"]="+268", ["ET"]="+251",["FJ"]="+679",["FI"]="+358",
        ["FR"]="+33",  ["GA"]="+241", ["GM"]="+220",["GE"]="+995",["DE"]="+49",
        ["GH"]="+233", ["GR"]="+30",  ["GD"]="+1-473",["GT"]="+502",["GN"]="+224",
        ["GW"]="+245", ["GY"]="+592", ["HT"]="+509",["HN"]="+504",["HU"]="+36",
        ["IS"]="+354", ["IN"]="+91",  ["ID"]="+62", ["IR"]="+98", ["IQ"]="+964",
        ["IE"]="+353", ["IL"]="+972", ["IT"]="+39", ["JM"]="+1-876",["JP"]="+81",
        ["JO"]="+962", ["KZ"]="+7",   ["KE"]="+254",["KI"]="+686",["KP"]="+850",
        ["KR"]="+82",  ["KW"]="+965", ["KG"]="+996",["LA"]="+856",["LV"]="+371",
        ["LB"]="+961", ["LS"]="+266", ["LR"]="+231",["LY"]="+218",["LI"]="+423",
        ["LT"]="+370", ["LU"]="+352", ["MG"]="+261",["MW"]="+265",["MY"]="+60",
        ["MV"]="+960", ["ML"]="+223", ["MT"]="+356",["MH"]="+692",["MR"]="+222",
        ["MU"]="+230", ["MX"]="+52",  ["FM"]="+691",["MD"]="+373",["MC"]="+377",
        ["MN"]="+976", ["ME"]="+382", ["MA"]="+212",["MZ"]="+258",["MM"]="+95",
        ["NA"]="+264", ["NR"]="+674", ["NP"]="+977",["NL"]="+31", ["NZ"]="+64",
        ["NI"]="+505", ["NE"]="+227", ["NG"]="+234",["MK"]="+389",["NO"]="+47",
        ["OM"]="+968", ["PK"]="+92",  ["PW"]="+680",["PS"]="+970",["PA"]="+507",
        ["PG"]="+675", ["PY"]="+595", ["PE"]="+51", ["PH"]="+63", ["PL"]="+48",
        ["PT"]="+351", ["QA"]="+974", ["RO"]="+40", ["RU"]="+7",  ["RW"]="+250",
        ["KN"]="+1-869",["LC"]="+1-758",["VC"]="+1-784",["WS"]="+685",["SM"]="+378",
        ["ST"]="+239", ["SA"]="+966", ["SN"]="+221",["RS"]="+381",["SC"]="+248",
        ["SL"]="+232", ["SG"]="+65",  ["SK"]="+421",["SI"]="+386",["SB"]="+677",
        ["SO"]="+252", ["ZA"]="+27",  ["SS"]="+211",["ES"]="+34", ["LK"]="+94",
        ["SD"]="+249", ["SR"]="+597", ["SE"]="+46", ["CH"]="+41", ["SY"]="+963",
        ["TW"]="+886", ["TJ"]="+992", ["TZ"]="+255",["TH"]="+66", ["TL"]="+670",
        ["TG"]="+228", ["TO"]="+676", ["TT"]="+1-868",["TN"]="+216",["TR"]="+90",
        ["TM"]="+993", ["TV"]="+688", ["UG"]="+256",["UA"]="+380",["AE"]="+971",
        ["GB"]="+44",  ["US"]="+1",   ["UY"]="+598",["UZ"]="+998",["VU"]="+678",
        ["VA"]="+379", ["VE"]="+58",  ["VN"]="+84", ["YE"]="+967",["ZM"]="+260",
        ["ZW"]="+263"
    };

    public AuthService(
        UserManager<AppUser>  userManager,
        IUnitOfWork           unitOfWork,
        IJwtService           jwtService,
        IEmailService         emailService,
        IConfiguration        config,
        ILogger<AuthService>  logger,
        IBookingRepository    bookingRepository,
        ISeatRepository       seatRepository,
        IRepository<SeatReservation> seatReservationRepository,
        IRepository<BookingExtra> bookingExtraRepository,
        IRepository<SeatHold> seatHoldRepository,
        IPaymentTransactionRepository paymentTransactionRepository)
    {
        _userManager               = userManager;
        _unitOfWork                = unitOfWork;
        _jwtService                = jwtService;
        _emailService              = emailService;
        _config                    = config;
        _logger                    = logger;
        _bookingRepository         = bookingRepository;
        _seatRepository            = seatRepository;
        _seatReservationRepository = seatReservationRepository;
        _bookingExtraRepository    = bookingExtraRepository;
        _seatHoldRepository        = seatHoldRepository;
        _paymentTransactionRepository = paymentTransactionRepository;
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
            PhoneCountryCode             = request.CountryCode.ToUpperInvariant(),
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
            // Generate a new password reset token
            var rawToken     = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = Uri.EscapeDataString(rawToken);
            var encodedEmail = Uri.EscapeDataString(user.Email ?? "");

            // Hash the token and store it for validation
            // This allows us to track which token is currently valid
            user.PasswordResetTokenHash = ComputeTokenHash(rawToken);
            user.PasswordResetTokenCreatedAt = DateTime.UtcNow;
            user.PasswordResetTokenUsed = false; // New token is unused
            user.UpdatedAt = DateTime.UtcNow;

            await _userManager.UpdateAsync(user);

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

        // Validate token exists and matches
        var tokenHash = ComputeTokenHash(request.Token);
        
        if (string.IsNullOrEmpty(user.PasswordResetTokenHash) ||
            user.PasswordResetTokenHash != tokenHash)
        {
            throw new InvalidOperationException(
                "Invalid or expired reset link. Please request a new one.");
        }

        // Check if token has expired (1 hour validity)
        if (user.PasswordResetTokenCreatedAt.HasValue)
        {
            var tokenAge = DateTime.UtcNow - user.PasswordResetTokenCreatedAt.Value;
            if (tokenAge.TotalHours > 1)
            {
                throw new InvalidOperationException(
                    "This reset link has expired. Please request a new one.");
            }
        }

        // Note: PasswordResetTokenUsed is already set to true by ValidatePasswordResetTokenAsync
        // when the user opened the reset page. We don't check it here because this is the
        // legitimate password reset operation following that validation.

        // ASP.NET Identity will also validate the token
        var result = await _userManager.ResetPasswordAsync(
            user, request.Token, request.NewPassword);

        if (!result.Succeeded)
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(e => e.Description)));

        // Clear tracking fields after successful reset
        // This prevents resend from generating new tokens for this completed reset
        user.PasswordResetTokenHash = null;
        user.PasswordResetTokenCreatedAt = null;
        user.PasswordResetTokenUsed = false;
        user.UpdatedAt = DateTime.UtcNow;

        await _userManager.UpdateAsync(user);
    }

    /// <summary>
    /// Validates that a password reset token is current and unused.
    /// Called when the user lands on reset_password.html to mark the token as consumed (single-use).
    /// </summary>
    public async Task<bool> ValidatePasswordResetTokenAsync(
        string email,
        string token,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
            return false;

        // Check if token matches the current one
        var tokenHash = ComputeTokenHash(token);
        
        if (string.IsNullOrEmpty(user.PasswordResetTokenHash) ||
            user.PasswordResetTokenHash != tokenHash)
        {
            return false;
        }

        // Check if token has expired (1 hour validity)
        if (user.PasswordResetTokenCreatedAt.HasValue)
        {
            var tokenAge = DateTime.UtcNow - user.PasswordResetTokenCreatedAt.Value;
            if (tokenAge.TotalHours > 1)
            {
                // Token expired - clear it
                user.PasswordResetTokenHash = null;
                user.PasswordResetTokenCreatedAt = null;
                user.PasswordResetTokenUsed = false;
                await _userManager.UpdateAsync(user);
                return false;
            }
        }

        // Check if token has already been used
        if (user.PasswordResetTokenUsed)
        {
            return false;
        }

        // Mark token as used (single-use behavior)
        user.PasswordResetTokenUsed = true;
        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        return true;
    }

    /// <summary>
    /// Computes SHA256 hash of a token for storage and comparison.
    /// We don't store tokens in plain text for security.
    /// </summary>
    private static string ComputeTokenHash(string token)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(token);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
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

        // ── Parse phone into calling code + subscriber number ─────────
        // PhoneCountryCode stores the ISO-3166 code (e.g. "AZ") that the user
        // selected during registration.  We use a static ISO → calling-code map
        // to look up the exact prefix (e.g. "+994") and strip it from the stored
        // PhoneNumber, giving us accurate CallingCode + SubscriberPhone.
        //
        // If PhoneCountryCode is empty (legacy rows registered before this field
        // was added) we fall back to the old length-based heuristic.
        string? callingCode     = null;
        string? subscriberPhone = null;

        var rawPhone = user.PhoneNumber;
        if (!string.IsNullOrWhiteSpace(rawPhone))
        {
            // Try exact lookup first (accurate for all new registrations)
            if (!string.IsNullOrWhiteSpace(user.PhoneCountryCode) &&
                _isoToCallingCode.TryGetValue(user.PhoneCountryCode.ToUpperInvariant(), out var exactCode))
            {
                callingCode = exactCode;
                // Strip calling code from stored phone (handle both "+994…" and "994…")
                var withPlus    = exactCode;                  // e.g. "+994"
                var withoutPlus = exactCode.TrimStart('+');   // e.g. "994"

                if (rawPhone.StartsWith(withPlus))
                    subscriberPhone = rawPhone[withPlus.Length..];
                else if (rawPhone.StartsWith(withoutPlus))
                    subscriberPhone = rawPhone[withoutPlus.Length..];
                else
                    subscriberPhone = rawPhone; // unexpected format — return as-is
            }
            else
            {
                // Legacy fallback: heuristic length-based split (4→1 digits).
                // Least-significant risk: users registered before PhoneCountryCode
                // was added will have a best-effort split that is correct for most
                // 3-digit calling codes (e.g. +994, +995, +374).
                var digits = rawPhone.StartsWith("+") ? rawPhone[1..] : rawPhone;
                foreach (var len in new[] { 3, 2, 4, 1 })   // 3 first — most common
                {
                    if (digits.Length > len)
                    {
                        callingCode     = "+" + digits[..len];
                        subscriberPhone = digits[len..];
                        break;
                    }
                }
            }
        }

        return new UserProfileResponse
        {
            ParticipantNumber     = user.ParticipantNumber,
            FirstName             = user.FirstName,
            LastName              = user.LastName,
            FullName              = $"{user.FirstName} {user.LastName}",
            Email                 = user.Email ?? string.Empty,

            // Identity fields — ISO 8601 date strings, enum name strings
            BirthDate             = user.BirthDate != default
                ? user.BirthDate.ToString("yyyy-MM-dd")
                : null,
            Gender                = user.Gender.ToString().ToLowerInvariant(),
            CitizenshipCountryCode = user.CitizenshipCountryCode,
            DocumentType          = user.DocumentType.ToString(),
            DocumentNumber        = user.DocumentNumber,
            ExpiryDate            = user.ExpiryDate != default
                ? user.ExpiryDate.ToString("yyyy-MM-dd")
                : null,

            // Phone — split into calling code and subscriber
            CallingCode           = callingCode,
            SubscriberPhone       = subscriberPhone,
            PhoneCountryCode      = user.PhoneCountryCode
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

    // ══════════════════════════════════════════════════════════════════
    // VERIFY PASSWORD (Real-time validation)
    // ══════════════════════════════════════════════════════════════════

    /// <summary>
    /// Verifies if the provided password matches the user's current password.
    /// Used for real-time validation without changing the password.
    /// </summary>
    public async Task<bool> VerifyPasswordAsync(
        string userId,
        string password,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return false;
        
        return await _userManager.CheckPasswordAsync(user, password);
    }

    // ══════════════════════════════════════════════════════════════════
    // CHANGE PASSWORD
    // ══════════════════════════════════════════════════════════════════

    /// <summary>
    /// Changes the authenticated user's password.
    /// Verifies the current password before applying the change.
    /// </summary>
    public async Task ChangePasswordAsync(
        string userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        // Verify current password
        var isCurrentValid = await _userManager.CheckPasswordAsync(user, currentPassword);
        if (!isCurrentValid)
            throw new UnauthorizedAccessException("Current password is incorrect.");

        // Check if new password is same as current password
        if (currentPassword == newPassword)
            throw new InvalidOperationException("New password cannot be the same as current password.");

        // Change to new password
        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Password change failed: {errors}");
        }
    }

    // ══════════════════════════════════════════════════════════════════
    // DELETE ACCOUNT
    // ══════════════════════════════════════════════════════════════════

    /// <summary>
    /// Permanently deletes the user account and processes all related bookings.
    /// 
    /// Logic:
    /// 1. Pending/Confirmed bookings: Cancel and release seats (keep booking record for history)
    /// 2. CheckedIn bookings: Keep (UserId set to null automatically via FK SetNull cascade)
    /// 3. Already Cancelled bookings: Keep (no further action needed)
    /// 4. Delete user account
    /// 
    /// After deletion, the same email/phone/document can be used for new registrations.
    /// CheckedIn and Cancelled bookings remain in the system with UserId=null.
    /// 
    /// Note: Cleanup of finished checked-in bookings is handled separately by
    /// BookingCleanupService (scheduled background job), not during account deletion.
    /// This keeps account deletion and historical trip cleanup as separate concerns.
    /// </summary>
    public async Task DeleteAccountAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        // ── 1. Fetch all user bookings ────────────────────────────────
        var bookings = await _bookingRepository.GetByUserIdAsync(userId, cancellationToken);

        // ── 2. Process active bookings (Pending/Confirmed) ────────────
        // Cancel these bookings and release seats, but keep booking records for history
        await CancelActiveBookingsAsync(bookings, cancellationToken);

        // ── 3. CheckedIn bookings ──────────────────────────────────────
        // Keep in database. UserId will be set to null automatically via FK SetNull cascade.
        // Finished trips will be cleaned up later by BookingCleanupService.
        var checkedInCount = bookings.Count(b => b.Status == Domain.Enums.BookingStatus.CheckedIn);
        if (checkedInCount > 0)
        {
            _logger.LogInformation(
                "DeleteAccount: Preserving {Count} checked-in bookings (UserId will be nulled)",
                checkedInCount);
        }

        // ── 4. Already Cancelled bookings ─────────────────────────────
        // Keep in database as historical records. UserId will be nulled by FK cascade.
        var cancelledCount = bookings.Count(b => b.Status == Domain.Enums.BookingStatus.Cancelled);
        if (cancelledCount > 0)
        {
            _logger.LogInformation(
                "DeleteAccount: Preserving {Count} already cancelled bookings (UserId will be nulled)",
                cancelledCount);
        }

        // ── 5. Delete the user account ────────────────────────────────
        var deleteResult = await _userManager.DeleteAsync(user);
        if (!deleteResult.Succeeded)
        {
            var errors = string.Join(", ", deleteResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Account deletion failed: {errors}");
        }

        _logger.LogInformation(
            "DeleteAccount: User {UserId} deleted. Bookings preserved: {CheckedIn} checked-in, {Cancelled} cancelled",
            userId, checkedInCount, cancelledCount);
    }

    /// <summary>
    /// Cancels active bookings (Pending/Confirmed) during account deletion.
    /// - Marks bookings as Cancelled (keeps booking record for history)
    /// - Releases seats back to available
    /// - Removes seat holds and reservations
    /// - Creates refund transaction records for paid bookings
    /// </summary>
    private async Task CancelActiveBookingsAsync(
        IEnumerable<Booking> bookings,
        CancellationToken cancellationToken)
    {
        var activeBookings = bookings
            .Where(b => b.Status == Domain.Enums.BookingStatus.Pending || 
                       b.Status == Domain.Enums.BookingStatus.Confirmed)
            .ToList();

        if (!activeBookings.Any())
        {
            _logger.LogInformation("DeleteAccount: No active bookings to cancel");
            return;
        }

        foreach (var booking in activeBookings)
        {
            _logger.LogInformation(
                "DeleteAccount: Cancelling booking {BookingRef} with status {Status}",
                booking.BookingReference, booking.Status);

            // ── 1. Delete SeatHolds (temporary holds during checkout) ─────
            if (!string.IsNullOrWhiteSpace(booking.SelectedSeat))
            {
                var seatCodes = booking.SelectedSeat.Split(',',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                // Skip if flight was deleted
                if (!booking.FlightId.HasValue)
                {
                    continue;
                }

                foreach (var code in seatCodes)
                {
                    var seat = await _seatRepository.GetSeatByCodeAsync(
                        booking.FlightId.Value, code, cancellationToken);
                    
                    if (seat is not null)
                    {
                        // Find any holds for this specific seat on this flight
                        var holds = (await _seatHoldRepository.GetAllAsync(cancellationToken))
                            .Where(h => h.FlightId == booking.FlightId.Value && h.SeatId == seat.Id)
                            .ToList();
                        
                        if (holds.Any())
                        {
                            _logger.LogInformation(
                                "DeleteAccount: Deleting {Count} SeatHolds for seat {SeatCode} on booking {BookingRef}",
                                holds.Count, code, booking.BookingReference);
                            
                            foreach (var hold in holds)
                            {
                                _seatHoldRepository.Remove(hold);
                            }
                        }
                    }
                }
            }

            // ── 2. Delete SeatReservations (confirmed seat assignments) ───
            if (booking.SeatReservations?.Any() == true)
            {
                _logger.LogInformation(
                    "DeleteAccount: Deleting {Count} SeatReservations for booking {BookingRef}",
                    booking.SeatReservations.Count, booking.BookingReference);
                
                foreach (var seatReservation in booking.SeatReservations.ToList())
                {
                    _seatReservationRepository.Remove(seatReservation);
                }
            }

            // ── 3. Release Seats back to Available ────────────────────────
            if (!string.IsNullOrWhiteSpace(booking.SelectedSeat))
            {
                // Skip if flight was deleted
                if (!booking.FlightId.HasValue)
                {
                    continue;
                }
                
                var seatCodes = booking.SelectedSeat.Split(',',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                
                _logger.LogInformation(
                    "DeleteAccount: Releasing {Count} seats for booking {BookingRef}: {Seats}",
                    seatCodes.Length, booking.BookingReference, string.Join(", ", seatCodes));

                foreach (var code in seatCodes)
                {
                    var seat = await _seatRepository.GetSeatByCodeAsync(
                        booking.FlightId.Value, code, cancellationToken);
                    if (seat is not null)
                    {
                        _logger.LogInformation(
                            "DeleteAccount: Releasing seat {SeatCode} on flight {FlightId} (was {OldStatus})",
                            code, booking.FlightId.Value, seat.Status);
                        
                        seat.Status = Domain.Enums.SeatStatus.Available;
                        _seatRepository.Update(seat);
                    }
                }
            }
            
            // ── 4. Create Refund Transaction ──────────────────────────────
            // Only create refund for Confirmed bookings (Pending bookings haven't been paid yet)
            if (booking.Status == Domain.Enums.BookingStatus.Confirmed)
            {
                // Full refund for account deletion (100% refund regardless of time until departure)
                var refundAmountCents = (long)(booking.GrandTotal * 100); // Convert USD to cents

                var refundTransaction = new PaymentTransaction
                {
                    BookingId = booking.Id,
                    TransactionType = Domain.Enums.PaymentTransactionType.Refund,
                    PaymentIntentId = $"refund_account_deletion_{booking.BookingReference}_{DateTime.UtcNow:yyyyMMddHHmmss}",
                    TransactionId = $"txn_refund_{booking.BookingReference}_{DateTime.UtcNow:yyyyMMddHHmmss}",
                    AmountCents = refundAmountCents,
                    Currency = "usd",
                    Status = Domain.Enums.PaymentTransactionStatus.Succeeded, // Mark as Succeeded immediately (no real gateway)
                    FailureReason = null,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _paymentTransactionRepository.AddAsync(refundTransaction);

                _logger.LogInformation(
                    "DeleteAccount: Created refund transaction (Succeeded) for booking {BookingRef} - Amount: ${Amount:F2} ({AmountCents} cents)",
                    booking.BookingReference, booking.GrandTotal, refundAmountCents);
            }
            else
            {
                _logger.LogInformation(
                    "DeleteAccount: Skipping refund creation for Pending booking {BookingRef} (not yet paid)",
                    booking.BookingReference);
            }
            
            // ── 5. Mark Booking as Cancelled (keep record for history) ────
            booking.Status = Domain.Enums.BookingStatus.Cancelled;
            booking.UpdatedAt = DateTime.UtcNow;
            _bookingRepository.Update(booking);
            
            _logger.LogInformation(
                "DeleteAccount: Booking {BookingRef} marked as Cancelled (preserved for history)",
                booking.BookingReference);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "DeleteAccount: Successfully cancelled {Count} active bookings (preserved for history)",
            activeBookings.Count);
    }
}
