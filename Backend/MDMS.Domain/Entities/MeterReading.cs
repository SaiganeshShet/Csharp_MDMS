namespace MDMS.Domain.Entities;

/// <summary>
/// Recorded kWh consumption reading for a specific meter at a UTC timestamp.
/// </summary>
public class MeterReading
{
    public Guid Id { get; set; }
    public Guid MeterId { get; set; }
    public decimal ValueKwh { get; set; }
    public DateTime Timestamp { get; set; }
    public string? Source { get; set; }
    public string? Notes { get; set; }

    public Meter Meter { get; set; } = null!;
}
