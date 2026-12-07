namespace MDMS.Domain.Entities;

/// <summary>
/// System-wide enterprise configuration defaults.
/// </summary>
public class EnterpriseSettings
{
    public Guid Id { get; set; }
    public int DataRetentionDays { get; set; } = 365;
    public int AutoLogoutMinutes { get; set; } = 30;
    public int AuditRetentionDays { get; set; } = 730;
    public string TimeZone { get; set; } = "Asia/Kolkata";
    public string DefaultLanguage { get; set; } = "en-IN";
    public string Currency { get; set; } = "INR";
    public bool DefaultEmailNotificationsEnabled { get; set; } = true;
    public bool DefaultSmsNotificationsEnabled { get; set; }
    public bool DefaultInAppNotificationsEnabled { get; set; } = true;
    public DateTime UpdatedUtc { get; set; }
}
