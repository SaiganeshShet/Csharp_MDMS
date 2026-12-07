namespace MDMS.Domain.Enums;

/// <summary>
/// Operational status of a utility meter.
/// </summary>
public enum MeterStatus
{
    Active = 1,
    Inactive = 2,
    Faulty = 3,
    Disconnected = 4
}
