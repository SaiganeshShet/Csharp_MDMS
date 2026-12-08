namespace MDMS.Application.DTOs.Imports;

public sealed record ImportRowResultDto(int RowNumber,string Status,string? Error);
public sealed record ImportPreviewDto(Guid JobId,string ImportType,int TotalRows,int ValidRows,int InvalidRows,IReadOnlyList<ImportRowResultDto> Rows);
public sealed record ImportConfirmDto(Guid JobId,string Status,int ImportedRows);
public sealed record CsvExportDto(byte[] Content,string FileName,string ContentType="text/csv; charset=utf-8");
public sealed record BulkActionRequest(IReadOnlyList<Guid> Ids);
public sealed record BulkRecordOutcomeDto(Guid Id,string Status,string? Error);
public sealed record BulkActionResultDto(int Succeeded,int Failed,IReadOnlyList<BulkRecordOutcomeDto> Outcomes);
