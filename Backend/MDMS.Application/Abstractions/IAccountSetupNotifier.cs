namespace MDMS.Application.Abstractions;

public interface IAccountSetupNotifier
{
    Task SendAsync(string email,string displayName,string resetToken,CancellationToken cancellationToken);
}
