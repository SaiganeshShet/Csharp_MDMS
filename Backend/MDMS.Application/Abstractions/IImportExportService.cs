using MDMS.Application.DTOs.Imports;
using MDMS.Application.DTOs.Reads;

namespace MDMS.Application.Abstractions;

public interface IImportExportService
{
    Task<CsvExportDto> ExportMetersAsync(ReadQuery filters,CancellationToken ct);
    Task<CsvExportDto> ExportCustomersAsync(ReadQuery filters,CancellationToken ct);
    Task<ImportPreviewDto> PreviewCustomersAsync(Stream csv,string fileName,CancellationToken ct);
    Task<ImportPreviewDto> PreviewMetersAsync(Stream csv,string fileName,CancellationToken ct);
    Task<ImportConfirmDto> ConfirmAsync(Guid jobId,CancellationToken ct);
    Task<CsvExportDto> ExportErrorsAsync(Guid jobId,CancellationToken ct);
    Task<BulkActionResultDto> BulkDeactivateMetersAsync(BulkActionRequest request,CancellationToken ct);
    Task<BulkActionResultDto> BulkDeactivateCustomersAsync(BulkActionRequest request,CancellationToken ct);
}
