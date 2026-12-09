namespace MDMS.Application.DTOs.Reports;

public sealed record ConsumptionReportDto(DateTime FromUtc, DateTime ToUtc, decimal TotalConsumption,
    int ReadingCount, string? ZoneContext, string? MeterContext, IReadOnlyList<ConsumptionPointDto> Trend);
public sealed record ConsumptionPointDto(DateTime PeriodUtc, decimal Consumption);
public sealed record MeterReportDto(Guid MeterId, string MeterNumber, string ZoneName, DateTime FromUtc,
    DateTime ToUtc, decimal TotalConsumption, IReadOnlyList<MeterReadingReportDto> Readings);
public sealed record MeterReadingReportDto(DateTime TimestampUtc, decimal ValueKwh);
public sealed record ZoneComparisonDto(Guid ZoneId, string ZoneName, decimal TotalConsumption,
    IReadOnlyList<ConsumptionPointDto> Trend);
public sealed record EnterpriseComparisonDto(DateTime FromUtc, DateTime ToUtc,
    IReadOnlyList<ZoneComparisonDto> Zones);
public sealed record AuditExportFilter(DateTime FromUtc, DateTime ToUtc, Guid? UserId = null,
    string? Action = null, string? Resource = null, string? Status = null, string Format = "csv");
public sealed record ReportFileDto(byte[] Content, string ContentType, string FileName);
