using System.Net;
using System.Net.Mail;
using MDMS.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace MDMS.Infrastructure.Queries;

public sealed class AccountSetupNotifier(IConfiguration configuration) : IAccountSetupNotifier
{
    public async Task SendAsync(string email,string displayName,string resetToken,CancellationToken ct)
    {
        var smtp=configuration.GetSection("Smtp");
        var host=smtp["Host"]; var from=smtp["FromEmail"];
        if(string.IsNullOrWhiteSpace(host)||string.IsNullOrWhiteSpace(from))
            throw new InvalidOperationException("SMTP is not configured; account setup email could not be sent.");
        var baseUrl=configuration["Frontend:BaseUrl"]?.TrimEnd('/')??"";
        var link=$"{baseUrl}/account/setup?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(resetToken)}";
        using var message=new MailMessage{From=new MailAddress(from,smtp["FromName"]),Subject="Set up your MDMS account",Body=$"Hello {WebUtility.HtmlEncode(displayName)},\n\nSet your password using this link: {link}",IsBodyHtml=false};
        message.To.Add(email);
        using var client=new SmtpClient(host,int.TryParse(smtp["Port"],out var port)?port:587){EnableSsl=bool.TryParse(smtp["EnableSsl"],out var ssl)&&ssl};
        var username=smtp["Username"]; var password=smtp["Password"];
        if(!string.IsNullOrWhiteSpace(username))client.Credentials=new NetworkCredential(username,password);
        await client.SendMailAsync(message,ct);
    }
}
