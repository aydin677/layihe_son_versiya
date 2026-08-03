using System.Net;
using System.Net.Mail;
using Eiphorus.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration        _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendPasswordResetEmailAsync(
        string            toEmail,
        string            participantNumber,
        string            resetLink,
        CancellationToken cancellationToken = default)
    {
        var section = _config.GetSection("Email");

        var host     = section["SmtpHost"]     ?? "smtp.gmail.com";
        var portStr  = section["SmtpPort"]     ?? "587";
        var user     = section["SmtpUser"];
        var pass     = section["SmtpPassword"];
        var fromAddr = section["FromAddress"]  ?? user ?? string.Empty;
        var fromName = section["FromName"]     ?? "Eiphorus Airlines";
        var port     = int.TryParse(portStr, out var p) ? p : 587;
        var enableSsl = !string.Equals(
            section["EnableSsl"], "false", StringComparison.OrdinalIgnoreCase);

        _logger.LogDebug(
            "EmailService → SmtpHost={Host} Port={Port} SSL={Ssl} User={User} FromAddress={From}",
            host, port, enableSsl, user, fromAddr);

        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
        {
            _logger.LogError(
                "SMTP credentials missing. Run: " +
                "dotnet user-secrets set \"Email:SmtpUser\" \"you@gmail.com\" && " +
                "dotnet user-secrets set \"Email:SmtpPassword\" \"app-password\"");
            throw new InvalidOperationException(
                "Email:SmtpUser and Email:SmtpPassword must be set in User Secrets.");
        }

        if (string.IsNullOrWhiteSpace(fromAddr))
            fromAddr = user!;

        var year    = DateTime.UtcNow.Year;
        var subject = "Eiphorus Airlines — Password Reset";
        var body    = BuildPasswordResetEmailBody(participantNumber, resetLink, year);

        _logger.LogDebug(
            "Sending password reset email to {To}. Link preview: {Link}",
            toEmail, resetLink[..Math.Min(80, resetLink.Length)]);

        _logger.LogInformation(
            "[EmailService] PRE-SEND CHECK → From={From} To={To} Subject={Subject} BodyLength={Len} LinkHasToken={HasToken}",
            fromAddr,
            toEmail,
            subject,
            body.Length,
            resetLink.Contains("token="));

        await SendEmailAsync(fromAddr, fromName, toEmail, subject, body, user!, pass!, host, port, enableSsl);
    }

    public async Task SendEmailVerificationAsync(
        string            toEmail,
        string            participantNumber,
        string            verificationLink,
        string            language          = "en",
        CancellationToken cancellationToken = default)
    {
        var section = _config.GetSection("Email");

        var host     = section["SmtpHost"]     ?? "smtp.gmail.com";
        var portStr  = section["SmtpPort"]     ?? "587";
        var user     = section["SmtpUser"];
        var pass     = section["SmtpPassword"];
        var fromAddr = section["FromAddress"]  ?? user ?? string.Empty;
        var fromName = section["FromName"]     ?? "Eiphorus Airlines";
        var port     = int.TryParse(portStr, out var p) ? p : 587;
        var enableSsl = !string.Equals(
            section["EnableSsl"], "false", StringComparison.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
        {
            _logger.LogError("SMTP credentials missing.");
            throw new InvalidOperationException(
                "Email:SmtpUser and Email:SmtpPassword must be set in User Secrets.");
        }

        if (string.IsNullOrWhiteSpace(fromAddr))
            fromAddr = user!;

        var year = DateTime.UtcNow.Year;

        var (subject, heading, intro, btnText, validity, footer) = (language ?? "en").ToLowerInvariant() switch
        {
            "az" => (
                "Eiphorus Airlines — E-poçtunuzu Təsdiqləyin",
                "Eiphorus Airlines-ə Xoş Gəlmisiniz",
                "Qeydiyyat üçün təşəkkür edirik! Hesabınızı aktivləşdirmək üçün e-poçt ünvanınızı təsdiqləyin.",
                "E-poçtu Təsdiqlə",
                "Bu link <strong>24 saat</strong> ərzində etibarlıdır.",
                "Əgər bu hesabı siz yaratmamısınızsa, bu e-poçtu nəzərə almayın."
            ),
            "ru" => (
                "Eiphorus Airlines — Подтвердите вашу почту",
                "Добро пожаловать в Eiphorus Airlines",
                "Спасибо за регистрацию! Пожалуйста, подтвердите ваш адрес электронной почты для активации аккаунта.",
                "Подтвердить почту",
                "Эта ссылка действительна в течение <strong>24 часов</strong>.",
                "Если вы не создавали этот аккаунт, просто проигнорируйте это письмо."
            ),
            _ => (
                "Eiphorus Airlines — Verify Your Email",
                "Welcome to Eiphorus Airlines",
                "Thank you for registering! Please verify your email address to activate your account.",
                "Verify Email Address",
                "This link is valid for <strong>24 hours</strong>.",
                "If you did not create this account, you can safely ignore this email."
            )
        };

        var body = BuildVerificationEmailBody(heading, intro, btnText, validity, footer, verificationLink, year);

        _logger.LogDebug(
            "Sending verification email [{Lang}] to {To}. Link preview: {Link}",
            language, toEmail, verificationLink[..Math.Min(80, verificationLink.Length)]);

        _logger.LogInformation(
            "[EmailService] PRE-SEND CHECK (Verification) → From={From} To={To} Subject={Subject}",
            fromAddr, toEmail, subject);

        await SendEmailAsync(fromAddr, fromName, toEmail, subject, body, user!, pass!, host, port, enableSsl);
    }

    public async Task SendContactFormEmailAsync(
        string            fromName,
        string            fromEmail,
        string            subject,
        string            message,
        CancellationToken cancellationToken = default)
    {
        var section = _config.GetSection("Email");

        var host     = section["SmtpHost"]     ?? "smtp.gmail.com";
        var portStr  = section["SmtpPort"]     ?? "587";
        var user     = section["SmtpUser"];
        var pass     = section["SmtpPassword"];
        var fromAddr = section["FromAddress"]  ?? user ?? string.Empty;
        var smtpName = section["FromName"]     ?? "Eiphorus Airlines";
        var port     = int.TryParse(portStr, out var p) ? p : 587;
        var enableSsl = !string.Equals(
            section["EnableSsl"], "false", StringComparison.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
        {
            _logger.LogError("SMTP credentials missing.");
            throw new InvalidOperationException(
                "Email:SmtpUser and Email:SmtpPassword must be set in User Secrets.");
        }

        if (string.IsNullOrWhiteSpace(fromAddr))
            fromAddr = user!;

        var toEmail = "eiphorus.airlines@gmail.com";
        var emailSubject = $"Contact Form: {subject}";
        var year = DateTime.UtcNow.Year;
        var body = BuildContactFormEmailBody(fromName, fromEmail, subject, message, year);

        _logger.LogInformation(
            "[EmailService] Sending contact form email → From={FromName} ({FromEmail}) To={To} Subject={Subject}",
            fromName, fromEmail, toEmail, subject);

        await SendEmailAsync(fromAddr, smtpName, toEmail, emailSubject, body, user!, pass!, host, port, enableSsl);

        _logger.LogInformation(
            "[EmailService] Contact form email sent successfully → From={FromName} ({FromEmail})",
            fromName, fromEmail);
    }

    private async Task SendEmailAsync(
        string fromAddr,
        string fromName,
        string toEmail,
        string subject,
        string body,
        string user,
        string pass,
        string host,
        int    port,
        bool   enableSsl)
    {
        try
        {
            using var client = new SmtpClient(host, port)
            {
                Credentials    = new NetworkCredential(user, pass),
                EnableSsl      = enableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout        = 30_000
            };

            using var msg = new MailMessage
            {
                From       = new MailAddress(fromAddr, fromName),
                Subject    = subject,
                Body       = body,
                IsBodyHtml = true
            };
            msg.To.Add(toEmail);

            msg.ReplyToList.Add(new MailAddress(fromAddr, fromName));
            msg.Headers.Add("X-Mailer", "Eiphorus Airlines Mailer 1.0");

            await client.SendMailAsync(msg);

            _logger.LogInformation(
                "[EmailService] POST-SEND → SMTP accepted message for {To}. " +
                "Check spam/junk. From={From} SmtpUser={User} Match={Match}",
                toEmail, fromAddr, user,
                string.Equals(fromAddr, user, StringComparison.OrdinalIgnoreCase));
        }
        catch (SmtpException smtpEx)
        {
            _logger.LogError(smtpEx,
                "SMTP failure → StatusCode={Code} Message={Msg}",
                smtpEx.StatusCode, smtpEx.Message);

            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Unexpected error while sending email to {To}: {Type} — {Msg}",
                toEmail, ex.GetType().Name, ex.Message);
            throw;
        }
    }

    private static string BuildPasswordResetEmailBody(
        string participantNumber,
        string resetLink,
        int    year)
    {
        return $@"<!DOCTYPE html>
<html>
<head><meta charset=""UTF-8""></head>
<body style=""font-family:Arial,sans-serif;background:#f4f6fb;padding:40px 0;"">
  <div style=""max-width:520px;margin:0 auto;background:#fff;border-radius:16px;overflow:hidden;box-shadow:0 4px 24px rgba(0,0,0,.1);"">
    <div style=""background:#0A2342;padding:32px 40px;text-align:center;"">
      <h1 style=""color:#E8C905;margin:0;font-size:26px;letter-spacing:1px;"">Eiphorus Airlines</h1>
    </div>
    <div style=""padding:40px;"">
      <h2 style=""color:#0A2342;margin:0 0 8px;"">Password Reset Request</h2>
      <p style=""color:#555;margin:0 0 24px;"">We received a request to reset the password for your Eiphorus Airlines account.</p>
      <div style=""background:#f0f4ff;border-left:4px solid #0A2342;border-radius:8px;padding:16px 20px;margin-bottom:28px;"">
        <p style=""margin:0 0 6px;font-size:12px;color:#666;text-transform:uppercase;letter-spacing:.5px;"">Your Participant Code</p>
        <p style=""margin:0;font-size:22px;font-weight:700;color:#0A2342;letter-spacing:2px;"">{participantNumber}</p>
      </div>
      <p style=""color:#555;margin:0 0 20px;"">Click the button below to set a new password. This link is valid for <strong>1 hour</strong>.</p>
      <div style=""text-align:center;margin:0 0 28px;"">
        <a href=""{resetLink}"" style=""display:inline-block;background:#E8C905;color:#0A2342;text-decoration:none;padding:14px 36px;border-radius:10px;font-weight:700;font-size:16px;"">Reset Password</a>
      </div>
      <p style=""color:#999;font-size:12px;margin:0;"">If you did not request a password reset, you can safely ignore this email. Your password will remain unchanged.</p>
    </div>
    <div style=""background:#f9f9f9;padding:20px 40px;text-align:center;"">
      <p style=""color:#bbb;font-size:12px;margin:0;"">© {year} Eiphorus Airlines. All rights reserved.</p>
    </div>
  </div>
</body>
</html>";
    }

    private static string BuildVerificationEmailBody(
        string heading,
        string intro,
        string btnText,
        string validity,
        string footer,
        string verificationLink,
        int    year)
    {
        return $@"<!DOCTYPE html>
<html>
<head><meta charset=""UTF-8""></head>
<body style=""font-family:Arial,sans-serif;background:#f4f6fb;padding:40px 0;"">
  <div style=""max-width:520px;margin:0 auto;background:#fff;border-radius:16px;overflow:hidden;box-shadow:0 4px 24px rgba(0,0,0,.1);"">
    <div style=""background:#0A2342;padding:32px 40px;text-align:center;"">
      <h1 style=""color:#E8C905;margin:0;font-size:26px;letter-spacing:1px;"">Eiphorus Airlines</h1>
    </div>
    <div style=""padding:40px;"">
      <h2 style=""color:#0A2342;margin:0 0 8px;"">{heading}</h2>
      <p style=""color:#555;margin:0 0 28px;"">{intro}</p>
      <p style=""color:#555;margin:0 0 20px;"">{validity}</p>
      <div style=""text-align:center;margin:0 0 28px;"">
        <a href=""{verificationLink}"" style=""display:inline-block;background:#E8C905;color:#0A2342;text-decoration:none;padding:14px 36px;border-radius:10px;font-weight:700;font-size:16px;"">{btnText}</a>
      </div>
      <p style=""color:#999;font-size:12px;margin:0;"">{footer}</p>
    </div>
    <div style=""background:#f9f9f9;padding:20px 40px;text-align:center;"">
      <p style=""color:#bbb;font-size:12px;margin:0;"">© {year} Eiphorus Airlines. All rights reserved.</p>
    </div>
  </div>
</body>
</html>";
    }

    private static string BuildContactFormEmailBody(
        string fromName,
        string fromEmail,
        string subject,
        string message,
        int    year)
    {
        return $@"<!DOCTYPE html>
<html>
<head><meta charset=""UTF-8""></head>
<body style=""font-family:Arial,sans-serif;background:#f4f6fb;padding:40px 0;"">
  <div style=""max-width:600px;margin:0 auto;background:#fff;border-radius:16px;overflow:hidden;box-shadow:0 4px 24px rgba(0,0,0,.1);"">
    <div style=""background:#0A2342;padding:32px 40px;text-align:center;"">
      <h1 style=""color:#E8C905;margin:0;font-size:26px;letter-spacing:1px;"">Eiphorus Airlines</h1>
      <p style=""color:#fff;margin:8px 0 0;font-size:14px;"">Contact Form Submission</p>
    </div>
    <div style=""padding:40px;"">
      <div style=""background:#f0f4ff;border-left:4px solid #E8C905;border-radius:8px;padding:20px;margin-bottom:24px;"">
        <p style=""margin:0 0 8px;font-size:12px;color:#666;text-transform:uppercase;letter-spacing:.5px;"">From</p>
        <p style=""margin:0 0 4px;font-size:18px;font-weight:700;color:#0A2342;"">{WebUtility.HtmlEncode(fromName)}</p>
        <p style=""margin:0;font-size:14px;color:#666;"">{WebUtility.HtmlEncode(fromEmail)}</p>
      </div>
      <div style=""margin-bottom:24px;"">
        <p style=""margin:0 0 6px;font-size:12px;color:#666;text-transform:uppercase;letter-spacing:.5px;"">Subject</p>
        <p style=""margin:0;font-size:16px;color:#0A2342;font-weight:600;"">{WebUtility.HtmlEncode(subject)}</p>
      </div>
      <div style=""margin-bottom:24px;"">
        <p style=""margin:0 0 6px;font-size:12px;color:#666;text-transform:uppercase;letter-spacing:.5px;"">Message</p>
        <div style=""background:#f9f9f9;border-radius:8px;padding:16px;"">
          <p style=""margin:0;color:#333;line-height:1.6;white-space:pre-wrap;"">{WebUtility.HtmlEncode(message)}</p>
        </div>
      </div>
      <div style=""padding:16px;background:#fff9e6;border-radius:8px;border:1px solid #E8C905;"">
        <p style=""margin:0;font-size:12px;color:#666;""><strong>Submitted:</strong> {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p>
      </div>
    </div>
    <div style=""background:#f9f9f9;padding:20px 40px;text-align:center;"">
      <p style=""color:#bbb;font-size:12px;margin:0;"">© {year} Eiphorus Airlines. All rights reserved.</p>
    </div>
  </div>
</body>
</html>";
    }
}
