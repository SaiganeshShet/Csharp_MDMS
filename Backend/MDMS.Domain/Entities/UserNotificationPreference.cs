namespace MDMS.Domain.Entities;

/// <summary>
/// Per-user notification channel preferences.
/// </summary>
public class UserNotificationPreference
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public bool EmailEnabled { get; set; } = true;
    public bool SmsEnabled { get; set; }
    public uint RowVersion { get; set; }

    public ApplicationUser User { get; set; } = null!;
}
