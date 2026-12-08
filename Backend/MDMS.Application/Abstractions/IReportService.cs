using MDMS.Application.DTOs.Reports;

namespace MDMS.Application.Abstractions;

public interface IReportService
{
    Task<ConsumptionReportDto> ConsumptionAsync(DateTime fromUtc, DateTime toUtc, Guid? meterId, CancellationToken ct);
    Task<ReportFileDto> ExportConsumptionAsync(DateTime fromUtc, DateTime toUtc, Guid? meterId, string format, CancellationToken ct);
    Task<MeterReportDto> MeterAsync(Guid meterId, DateTime fromUtc, DateTime toUtc, CancellationToken ct);
    Task<EnterpriseComparisonDto> EnterpriseComparisonAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct);
    Task<ReportFileDto> ExportAuditLogsAsync(AuditExportFilter filter, CancellationToken ct);
    Task<ReportFileDto> BillPdfAsync(Guid billId, CancellationToken ct);
}
