using Eiphorus.Application.DTOs.Contact;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

/// <summary>
/// İletişim formu servis implementasyonu.
/// Mesajı DB'ye kaydeder ve e-posta gönderir.
/// </summary>
public class ContactService : IContactService
{
    private readonly IRepository<ContactMessage> _contactRepository;
    private readonly IUnitOfWork                 _unitOfWork;
    private readonly IEmailService               _emailService;

    public ContactService(
        IRepository<ContactMessage> contactRepository,
        IUnitOfWork unitOfWork,
        IEmailService emailService)
    {
        _contactRepository = contactRepository;
        _unitOfWork        = unitOfWork;
        _emailService      = emailService;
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

        // Save to database first
        await _contactRepository.AddAsync(message, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Send email notification to support team
        // DO NOT swallow exceptions - if email fails, the user should know
        await _emailService.SendContactFormEmailAsync(
            message.FullName,
            message.Email,
            message.Subject,
            message.Message,
            cancellationToken);
    }
}
