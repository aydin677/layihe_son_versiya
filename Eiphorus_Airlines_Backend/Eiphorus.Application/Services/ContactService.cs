using Eiphorus.Application.DTOs.Contact;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

/// <summary>
/// İletişim formu servis implementasyonu.
/// Mesajı DB'ye kaydeder; ileride e-posta gönderimi eklenecek.
/// </summary>
public class ContactService : IContactService
{
    private readonly IRepository<ContactMessage> _contactRepository;
    private readonly IUnitOfWork                 _unitOfWork;

    public ContactService(
        IRepository<ContactMessage> contactRepository,
        IUnitOfWork unitOfWork)
    {
        _contactRepository = contactRepository;
        _unitOfWork        = unitOfWork;
    }

    public async Task SendMessageAsync(
        ContactMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ArgumentException("Email is required.");

        if (string.IsNullOrWhiteSpace(request.Message))
            throw new ArgumentException("Message is required.");

        var message = new ContactMessage
        {
            FullName  = request.FullName.Trim(),
            Email     = request.Email.Trim().ToLowerInvariant(),
            Subject   = request.Subject.Trim(),
            Message   = request.Message.Trim(),
            IsRead    = false,
            CreatedAt = DateTime.UtcNow
        };

        await _contactRepository.AddAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // TODO: E-posta bildirimi (SMTP / SendGrid) ilerleyen aşamada
    }
}
