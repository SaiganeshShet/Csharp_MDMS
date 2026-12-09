using MDMS.Application.DTOs;

namespace MDMS.Application.Abstractions;

public interface IZoneAdminService
{
    Task<ZoneDashboardDto> DashboardAsync(CancellationToken ct);
    Task<ZonePage<ZoneMeterDto>> MetersAsync(int page,int pageSize,string? search,string? status,string? sort,string? sortDir,CancellationToken ct);
    Task<IReadOnlyList<string>> MeterNumbersAsync(CancellationToken ct);
    Task<IReadOnlyList<ZoneMeterDto>> MetersForExportAsync(string? search,string? status,CancellationToken ct);
    Task<ZoneMeterDetailsDto?> MeterAsync(Guid id,CancellationToken ct);
    Task<ZoneMeterDto> CreateMeterAsync(ZoneMeterWriteRequest request,CancellationToken ct);
    Task<ZoneMeterDto?> UpdateMeterAsync(Guid id,ZoneMeterWriteRequest request,CancellationToken ct);
    Task<bool> SetMeterStatusAsync(Guid id,bool active,CancellationToken ct);
    Task<IReadOnlyList<ZoneBulkOutcome>> BulkDeactivateMetersAsync(Guid[] ids,CancellationToken ct);
    Task<IReadOnlyList<ZoneMeterDto>> ImportMetersAsync(IReadOnlyList<ZoneMeterWriteRequest> rows,CancellationToken ct);
    Task<ZonePage<ZoneCustomerDto>> CustomersAsync(int page,int pageSize,string? search,string? status,CancellationToken ct);
    Task<ZoneCustomerDetailsDto?> CustomerAsync(Guid id,CancellationToken ct);
    Task<ZoneCustomerDto> CreateCustomerAsync(ZoneCustomerWriteRequest request,CancellationToken ct);
    Task<ZoneCustomerDto?> UpdateCustomerAsync(Guid id,ZoneCustomerWriteRequest request,CancellationToken ct);
    Task<bool> SetCustomerStatusAsync(Guid id,bool active,CancellationToken ct);
    Task<IReadOnlyList<ZoneAlertDto>> AlertsAsync(string? severity,string? status,CancellationToken ct);
    Task<ZoneSettingsDto> SettingsAsync(CancellationToken ct);
    Task<ZoneSettingsDto> UpdateSettingsAsync(ZoneSettingsDto request,CancellationToken ct);
    Task<ZoneReportDto> ReportAsync(DateTime from,DateTime to,Guid? meterId,CancellationToken ct);
}
