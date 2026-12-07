namespace MDMS.Domain.Entities;

/// <summary>
/// Non-sensitive audit trail entry recording user or system actions.
/// </summary>
public class AuditLog
{
    public Guid Id { get; set; }
    public Guid? ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Resource { get; set; } = string.Empty;
    public string? ResourceId { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public string? Metadata { get; set; }
    public DateTime TimestampUtc { get; set; }

    public ApplicationUser? ActorUser { get; set; }
}
