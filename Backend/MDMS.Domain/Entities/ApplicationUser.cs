using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace MDMS.Domain.Entities;

/// <summary>
/// Application user identity with role, status, and optional zone assignment.
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public UserRole Role { get; set; }
    public Guid? ZoneId { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Active;
    public DateTime CreatedUtc { get; set; }
    public uint RowVersion { get; set; }

    public Zone? Zone { get; set; }
    public ICollection<Zone> AdministeredZones { get; set; } = new List<Zone>();
    public ICollection<Meter> OwnedMeters { get; set; } = new List<Meter>();
    public ICollection<Bill> Bills { get; set; } = new List<Bill>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public UserNotificationPreference? NotificationPreference { get; set; }
}
