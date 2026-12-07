using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

/// <summary>
/// Monthly statement/bill record associated with a customer and meter.
/// </summary>
public class Bill
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public Guid MeterId { get; set; }
    public string Month { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; }
    public BillStatus Status { get; set; } = BillStatus.Pending;
    public DateTime? PaidOn { get; set; }

    public ApplicationUser Customer { get; set; } = null!;
    public Meter Meter { get; set; } = null!;
    public ICollection<BillDay> BillDays { get; set; } = new List<BillDay>();
}
