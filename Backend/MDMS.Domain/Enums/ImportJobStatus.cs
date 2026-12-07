namespace MDMS.Domain.Enums;

/// <summary>
/// Processing status of a bulk meter reading import job.
/// </summary>
public enum ImportJobStatus
{
    Pending = 1,
    Processing = 2,
    Completed = 3,
    CompletedWithErrors = 4,
    Failed = 5
}
