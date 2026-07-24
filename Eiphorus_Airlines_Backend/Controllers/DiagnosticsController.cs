using Eiphorus.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Eiphorus_Airlines.Controllers;

/// <summary>
/// Geçici teşhis endpoint'i — yalnızca Development ortamında aktif.
/// SMTP bağlantısını ve e-posta gönderimini doğrular.
/// Production'da bu controller tamamen devre dışı kalır.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class DiagnosticsController : ControllerBase
{
    private readonly IEmailService             _emailService;
    private readonly ILogger<DiagnosticsController> _logger;
    private readonly IWebHostEnvironment       _env;

    public DiagnosticsController(
        IEmailService                  emailService,
        ILogger<DiagnosticsController> logger,
        IWebHostEnvironment            env)
    {
        _emailService = emailService;
        _logger       = logger;
        _env          = env;
    }

    /// <summary>
    /// SMTP bağlantısını ve e-posta gönderimini test eder.
    /// POST /api/diagnostics/email-test
    /// Body: { "to": "test@example.com" }
    /// Yalnızca Development ortamında çalışır.
    /// </summary>
    [HttpPost("email-test")]
    public async Task<IActionResult> EmailTest(
        [FromBody] EmailTestRequest request,
        CancellationToken cancellationToken)
    {
        if (!_env.IsDevelopment())
            return NotFound();

        if (string.IsNullOrWhiteSpace(request.To))
            return BadRequest(new { error = "Field 'to' is required." });

        _logger.LogInformation("[DiagTest] Starting email test → {To}", request.To);

        try
        {
            await _emailService.SendPasswordResetEmailAsync(
                toEmail:           request.To,
                participantNumber: "EP-TEST",
                resetLink:         "http://127.0.0.1:5500/pages/auth/reset_password.html?email=test%40test.com&token=TEST_TOKEN",
                cancellationToken: cancellationToken);

            _logger.LogInformation("[DiagTest] Email sent successfully to {To}", request.To);

            return Ok(new
            {
                success = true,
                message = $"Test email sent to {request.To}. Check your inbox."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "[DiagTest] Email send FAILED: [{Type}] {Message}",
                ex.GetType().Name, ex.Message);

            // Inner exception da varsa logla
            if (ex.InnerException is not null)
                _logger.LogError(
                    "[DiagTest] Inner exception: [{Type}] {Message}",
                    ex.InnerException.GetType().Name,
                    ex.InnerException.Message);

            return StatusCode(500, new
            {
                success      = false,
                errorType    = ex.GetType().Name,
                errorMessage = ex.Message,
                innerMessage = ex.InnerException?.Message
            });
        }
    }
}

public record EmailTestRequest(string To);
