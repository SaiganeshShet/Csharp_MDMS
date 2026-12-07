namespace MDMS.Domain.Entities;

/// <summary>
/// Daily breakdown entry belonging to a monthly bill.
/// </summary>
public class BillDay
{
    public Guid Id { get; set; }
    public Guid BillId { get; set; }
    public DateTime Date { get; set; }
    public decimal Reading { get; set; }
    public decimal Consumption { get; set; }
    public decimal Cost { get; set; }

    public Bill Bill { get; set; } = null!;
}
