namespace Eiphorus.Domain.Entities;

/// <summary>
/// Home sayfası ve 24/7 Support sayfasındaki iletişim formundan gelen mesajlar.
/// </summary>
public class ContactMessage
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;
    public string Email    { get; set; } = string.Empty;
    public string Subject  { get; set; } = string.Empty;
    public string Message  { get; set; } = string.Empty;

    /// <summary>Mesajın okunup okunmadığı. Admin panel için.</summary>
    public bool IsRead { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
