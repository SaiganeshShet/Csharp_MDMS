namespace MDMS.Domain.Enums;

/// <summary>
/// Payment/settlement status of a monthly bill record.
/// </summary>
public enum BillStatus
{
    Pending = 1,
    Paid = 2,
    Overdue = 3
}
