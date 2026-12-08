namespace MDMS.Application.DTOs.Reads;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record ReadQuery(int Page = 1, int PageSize = 25, string? Search = null, string? Sort = null,
    string SortDir = "asc", string? Status = null, string? Zone = null, string? Role = null,
    string? Location = null, string? Severity = null, Guid? Meter = null, string? Month = null,
    decimal? Amount = null, DateTime? DueDate = null, Guid? User = null, string? Action = null,
    string? Resource = null, DateTime? From = null, DateTime? To = null, Guid? Id = null);

public sealed record ReadRecordDto(Guid Id, string Kind, string Name)
{
    public string? Status { get; init; }
    public Guid? ZoneId { get; init; }
    public Guid? OwnerId { get; init; }
    public string? Email { get; init; }
    public string? Role { get; init; }
    public string? Location { get; init; }
    public string? Number { get; init; }
    public decimal? Amount { get; init; }
    public string? Month { get; init; }
    public DateTime? Date { get; init; }
    public string? Description { get; init; }
    public decimal? Value { get; init; }
    public bool? IsRead { get; init; }
    public string? Severity { get; init; }
    public IReadOnlyList<ReadRecordDto>? Children { get; init; }
    public uint? Version { get; init; }
}

public sealed record DashboardDto(IReadOnlyDictionary<string, decimal> Stats,
    IReadOnlyDictionary<string, IReadOnlyList<decimal>> Series);

public sealed record ConsumptionDto(string Period, IReadOnlyList<string> Labels,
    IReadOnlyList<decimal> Values, decimal? PreviousPeriodTotal);

public sealed record ZoneSummaryDto(Guid ZoneId, int CustomerCount, decimal MonthlyConsumption, int CriticalAlertCount);
