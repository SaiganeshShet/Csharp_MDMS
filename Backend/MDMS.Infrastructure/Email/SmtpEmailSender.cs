using System.Net;
using System.Net.Mail;
using MDMS.Application.Abstractions;
using MDMS.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MDMS.Infrastructure.Email;

/// <summary>
/// Sends emails over SMTP (compatible with local smtp4dev/MailHog and authenticated relays).
/// </summary>
public sealed class SmtpEmailSender(
    IOptions<SmtpOptions> smtpOptions,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly SmtpOptions _options = smtpOptions.Value;

    public async Task SendAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.Host) || string.IsNullOrWhiteSpace(_options.FromEmail))
        {
            throw new InvalidOperationException("SMTP settings (Smtp:Host and Smtp:FromEmail) must be configured.");
        }

        using var message = new MailMessage
        {
            From = new MailAddress(_options.FromEmail, _options.FromName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(new MailAddress(toEmail));

        using var client = new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = _options.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        if (!string.IsNullOrWhiteSpace(_options.Username))
        {
            client.UseDefaultCredentials = false;
            client.Credentials = new NetworkCredential(_options.Username, _options.Password);
        }
        else
        {
            client.UseDefaultCredentials = false;
        }

        await client.SendMailAsync(message, cancellationToken);

        logger.LogInformation("Email with subject '{Subject}' dispatched via SMTP host {Host}:{Port}.",
            subject,
            _options.Host,
            _options.Port);
    }
}
