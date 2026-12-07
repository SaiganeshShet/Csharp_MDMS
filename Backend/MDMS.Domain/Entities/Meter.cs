using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

/// <summary>
/// Utility meter assigned to exactly one owner and one zone.
/// </summary>
public class Meter
{
    public Guid Id { get; set; }
    public string MeterNumber { get; set; } = string.Empty;
    public Guid OwnerId { get; set; }
    public Guid ZoneId { get; set; }
    public MeterStatus Status { get; set; } = MeterStatus.Active;
    public decimal? LastReadingKwh { get; set; }
    public DateTime? LastReadingUtc { get; set; }
    public DateTime InstalledDate { get; set; }
    public string TariffCategory { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public uint RowVersion { get; set; }

    public ApplicationUser Owner { get; set; } = null!;
    public Zone Zone { get; set; } = null!;
    public ICollection<MeterReading> Readings { get; set; } = new List<MeterReading>();
    public ICollection<Bill> Bills { get; set; } = new List<Bill>();
    public ICollection<Alert> Alerts { get; set; } = new List<Alert>();
}
