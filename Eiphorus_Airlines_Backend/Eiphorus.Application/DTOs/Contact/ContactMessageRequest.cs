namespace Eiphorus.Application.DTOs.Contact;

/// <summary>
/// İletişim formu isteği DTO'su.
/// </summary>
public class ContactMessageRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Email    { get; set; } = string.Empty;
    public string Subject  { get; set; } = string.Empty;
    public string Message  { get; set; } = string.Empty;
}
