using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

/// <summary>
/// Batch import job for staged customer, meter, or reading imports.
/// </summary>
public class ImportJob
{
    public Guid Id { get; set; }
    public Guid? ZoneId { get; set; }
    public Guid UploadedByUserId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ImportType { get; set; } = string.Empty;
    public ImportJobStatus Status { get; set; } = ImportJobStatus.Pending;
    public int TotalRows { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }

    public Zone? Zone { get; set; }
    public ApplicationUser UploadedByUser { get; set; } = null!;
    public ICollection<ImportJobRow> Rows { get; set; } = new List<ImportJobRow>();
}
