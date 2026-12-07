using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

/// <summary>
/// Operational alert scoped to a zone and optionally a specific meter.
/// </summary>
public class Alert
{
    public Guid Id { get; set; }
    public Guid ZoneId { get; set; }
    public Guid? MeterId { get; set; }
    public string Type { get; set; } = string.Empty;
    public AlertSeverity Severity { get; set; } = AlertSeverity.Info;
    public AlertStatus Status { get; set; } = AlertStatus.Open;
    public DateTime CreatedUtc { get; set; }

    public Zone Zone { get; set; } = null!;
    public Meter? Meter { get; set; }
}
