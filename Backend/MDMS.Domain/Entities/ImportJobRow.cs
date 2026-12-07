using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

/// <summary>
/// Individual row and validation outcome within an import job.
/// </summary>
public class ImportJobRow
{
    public Guid Id { get; set; }
    public Guid ImportJobId { get; set; }
    public int RowNumber { get; set; }
    public string? MeterNumber { get; set; }
    public decimal? ReadingValueKwh { get; set; }
    public DateTime? ReadingTimestampUtc { get; set; }
    public ImportRowStatus Status { get; set; } = ImportRowStatus.Pending;
    public string? ErrorMessage { get; set; }
    public string? RawData { get; set; }

    public ImportJob ImportJob { get; set; } = null!;
}
