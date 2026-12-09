namespace MDMS.Domain.Entities;

/// <summary>
/// User-targeted notification message.
/// </summary>
public class Notification
{
    public Guid Id { get; set; }
    public Guid RecipientUserId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedUtc { get; set; }
    public string? RelatedResource { get; set; }
    public uint RowVersion { get; set; }

    public ApplicationUser RecipientUser { get; set; } = null!;
}
