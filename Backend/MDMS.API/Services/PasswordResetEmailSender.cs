using System.Net;
using System.Net.Mail;
using System.Text.Encodings.Web;
using MDMS.Application.Options;
using Microsoft.Extensions.Options;

namespace MDMS.API.Services;

public sealed class PasswordResetEmailSender(IOptions<SmtpOptions> smtpOptions,IConfiguration configuration,ILogger<PasswordResetEmailSender> logger)
{
    public async Task TrySendAsync(string email,string token,CancellationToken ct)
    {
        var options=smtpOptions.Value;
        if(string.IsNullOrWhiteSpace(options.Host)||string.IsNullOrWhiteSpace(options.FromEmail)||
           options.Host.Contains("example",StringComparison.OrdinalIgnoreCase)||options.Username.Contains("CHANGE_ME",StringComparison.OrdinalIgnoreCase))
        { logger.LogWarning("Password reset email is not configured; no reset token was logged or returned.");return; }

        var frontendBase=(configuration["Frontend:BaseUrl"]??"https://localhost:7002").TrimEnd('/');
        var resetUrl=$"{frontendBase}/reset-password?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
        using var message=new MailMessage
        {
            From=new MailAddress(options.FromEmail,options.FromName),
            Subject="Reset your MDMS password",
            Body=$"<p>We received a request to reset your MDMS password.</p><p><a href=\"{HtmlEncoder.Default.Encode(resetUrl)}\">Reset password</a></p><p>If you did not request this, you can ignore this message.</p>",
            IsBodyHtml=true
        };
        message.To.Add(email);
        using var client=new SmtpClient(options.Host,options.Port)
        {
            EnableSsl=options.EnableSsl,
            Credentials=string.IsNullOrWhiteSpace(options.Username)?CredentialCache.DefaultNetworkCredentials:new NetworkCredential(options.Username,options.Password)
        };
        try{await client.SendMailAsync(message,ct);}
        catch(Exception ex) when(ex is SmtpException or OperationCanceledException)
        { logger.LogWarning("Password reset email delivery failed. Details: {FailureType}",ex.GetType().Name); }
    }
}
