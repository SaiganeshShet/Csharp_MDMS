namespace MDMS.Domain.Entities;

/// <summary>
/// Per-zone threshold and notification channel settings.
/// </summary>
public class ZoneSettings
{
    public Guid Id { get; set; }
    public Guid ZoneId { get; set; }
    public decimal HighConsumptionThresholdKwh { get; set; }
    public decimal LowConsumptionThresholdKwh { get; set; }
    public int AbnormalReadingFrequencyPerDay { get; set; }
    public int InactiveMeterDays { get; set; }
    public bool EmailNotificationsEnabled { get; set; } = true;
    public bool SmsNotificationsEnabled { get; set; }
    public bool InAppNotificationsEnabled { get; set; } = true;
    public DateTime UpdatedUtc { get; set; }

    public Zone Zone { get; set; } = null!;
}
