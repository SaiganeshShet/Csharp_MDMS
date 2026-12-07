using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

/// <summary>
/// Geographic management zone administered by a ZoneAdmin.
/// </summary>
public class Zone
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Pincode { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public Guid AdminUserId { get; set; }
    public ZoneStatus Status { get; set; } = ZoneStatus.Active;
    public uint RowVersion { get; set; }

    public ApplicationUser AdminUser { get; set; } = null!;
    public ZoneSettings? Settings { get; set; }
    public ICollection<ApplicationUser> Users { get; set; } = new List<ApplicationUser>();
    public ICollection<Meter> Meters { get; set; } = new List<Meter>();
    public ICollection<Alert> Alerts { get; set; } = new List<Alert>();
    public ICollection<ImportJob> ImportJobs { get; set; } = new List<ImportJob>();
}
