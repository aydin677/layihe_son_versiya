namespace Eiphorus.Application.DTOs.Admin;

/// <summary>
/// Admin panel user list item response.
/// Used for the users table in the admin panel.
/// </summary>
public class AdminUserListItemResponse
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string ParticipantNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    
    // Additional details (for modal)
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? BirthDate { get; set; }
    public string? Gender { get; set; }
    public string? CitizenshipCountryCode { get; set; }
    public string? DocumentType { get; set; }
    public string? DocumentNumber { get; set; }
    public string? ExpiryDate { get; set; }
    public string? PhoneCountryCode { get; set; }
    public DateTime CreatedAt { get; set; }
}
