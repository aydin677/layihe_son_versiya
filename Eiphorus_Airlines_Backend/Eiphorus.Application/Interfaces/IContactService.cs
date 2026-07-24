using Eiphorus.Application.DTOs.Contact;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// İletişim formu servis contract'ı.
/// </summary>
public interface IContactService
{
    Task SendMessageAsync(ContactMessageRequest request, CancellationToken cancellationToken = default);
}
