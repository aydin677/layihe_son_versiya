using Eiphorus.Application.DTOs.Contact;
using Eiphorus.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// İletişim formu işlemleri. Mesajı DB'ye kaydeder.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ContactController : ControllerBase
{
    private readonly IContactService _contactService;

    public ContactController(IContactService contactService)
    {
        _contactService = contactService;
    }

    /// <summary>
    /// İletişim formu gönderimi.
    /// POST /api/contact
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Send(
        [FromBody] ContactMessageRequest request,
        CancellationToken cancellationToken)
    {
        await _contactService.SendMessageAsync(request, cancellationToken);
        return Ok(new { message = "Your message has been received. We will get back to you shortly." });
    }
}
