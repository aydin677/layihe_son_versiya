namespace Eiphorus.Application.DTOs.Auth;

/// <summary>
/// Authenticated user profile returned by GET /api/auth/me.
/// Contains document-accurate name fields for display on checkout pages.
/// </summary>
public class UserProfileResponse
{
    public string ParticipantNumber { get; set; } = string.Empty;
    public string FirstName         { get; set; } = string.Empty;
    public string LastName          { get; set; } = string.Empty;

    /// <summary>Combined display name: "{FirstName} {LastName}"</summary>
    public string FullName          { get; set; } = string.Empty;

    public string Email             { get; set; } = string.Empty;
}
