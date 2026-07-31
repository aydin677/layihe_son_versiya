namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// Authenticated user profile returned by GET /api/auth/me.
/// Contains every identity field collected during registration so that
/// the Checkout page can pre-fill the "This passenger is me" form completely.
/// </summary>
public class UserProfileResponse
{
    public string ParticipantNumber { get; set; } = string.Empty;
    public string FirstName         { get; set; } = string.Empty;
    public string LastName          { get; set; } = string.Empty;

    /// <summary>Combined display name: "{FirstName} {LastName}"</summary>
    public string FullName          { get; set; } = string.Empty;

    public string Email             { get; set; } = string.Empty;

    // ── Identity / document fields ────────────────────────────────────

    /// <summary>ISO 8601 date string (yyyy-MM-dd) for the user's date of birth.</summary>
    public string? BirthDate              { get; set; }

    /// <summary>"male" | "female" (lowercase) matching checkout form values.</summary>
    public string? Gender                 { get; set; }

    /// <summary>ISO 3166-1 alpha-2 country code for citizenship. e.g. "AZ"</summary>
    public string? CitizenshipCountryCode { get; set; }

    /// <summary>"Passport" | "IdCard" — matches the backend DocumentType enum name.</summary>
    public string? DocumentType           { get; set; }

    /// <summary>
    /// Passport number, FIN code, or AA1234567 serial depending on DocumentType.
    /// Checkout maps this to the correct sub-field after detecting the format.
    /// </summary>
    public string? DocumentNumber         { get; set; }

    /// <summary>ISO 8601 date string (yyyy-MM-dd) for the document expiry date.</summary>
    public string? ExpiryDate             { get; set; }

    // ── Phone fields ──────────────────────────────────────────────────

    /// <summary>
    /// ISO 3166-1 alpha-2 phone country code (e.g. "AZ").
    /// Matches option values in the phone country code &lt;select&gt; in register.js,
    /// where each option's value is the ISO code (not the calling code string).
    /// The checkout phone country &lt;select&gt; stores phone_code strings ("+994"),
    /// so the frontend must use CallingCode to pre-select that dropdown.
    /// </summary>
    public string? PhoneCountryCode       { get; set; }

    /// <summary>
    /// International calling code including leading +, e.g. "+994".
    /// Accurately derived from PhoneCountryCode using a static ISO→code map.
    /// Matches the option values in the checkout phone country code dropdown.
    /// </summary>
    public string? CallingCode            { get; set; }

    /// <summary>
    /// National subscriber number WITHOUT calling code, e.g. "501234567" for AZ.
    /// For countries with prefixRequired=true this includes the prefix digits.
    /// The frontend splits prefix from subscriber using phone_validation.json.
    /// </summary>
    public string? SubscriberPhone        { get; set; }
}
