namespace MDMS.Domain.Enums;

/// <summary>
/// Processing outcome for an individual row inside an import job.
/// </summary>
public enum ImportRowStatus
{
    Pending = 1,
    Imported = 2,
    Failed = 3,
    Skipped = 4
}
