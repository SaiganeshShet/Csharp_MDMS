namespace MDMS.Application.Abstractions;

/// <summary>
/// Sends transactional emails without logging sensitive tokens or credentials.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default);
}
