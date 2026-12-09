using MDMS.Application.DTOs;

namespace MDMS.Application.Abstractions;

public interface IEnterpriseService
{
    Task<EnterpriseDashboardDto> DashboardAsync(CancellationToken ct);
    Task<EnterprisePage<EnterpriseZoneDto>> ZonesAsync(int page,int pageSize,string? search,string? status,CancellationToken ct);
    Task<EnterpriseZoneDetailsDto?> ZoneAsync(Guid id,CancellationToken ct);
    Task<EnterpriseZoneDto> CreateZoneAsync(EnterpriseZoneWriteRequest request,CancellationToken ct);
    Task<EnterpriseZoneDto?> UpdateZoneAsync(Guid id,EnterpriseZoneWriteRequest request,CancellationToken ct);
    Task<int?> SetZoneStatusAsync(Guid id,bool active,CancellationToken ct);
    Task<EnterprisePage<EnterpriseMeterDto>> MetersAsync(int page,int pageSize,string? search,string? status,Guid? zoneId,CancellationToken ct);
    Task<IReadOnlyList<EnterpriseMeterDto>> MetersForExportAsync(string? search,string? status,Guid? zoneId,CancellationToken ct);
    Task<EnterprisePage<EnterpriseUserDto>> UsersAsync(int page,int pageSize,string? search,string? role,string? status,Guid? zoneId,CancellationToken ct);
    Task<EnterpriseUserDto?> UserAsync(Guid id,CancellationToken ct);
    Task<EnterpriseUserDto?> UpdateUserAsync(Guid id,EnterpriseUserWriteRequest request,CancellationToken ct);
    Task<bool> SetUserStatusAsync(Guid id,bool active,CancellationToken ct);
    Task<EnterpriseUserCountsDto> UserCountsAsync(int year,CancellationToken ct);
    Task<IReadOnlyList<EnterpriseAlertDto>> AlertsAsync(string? severity,string? status,Guid? zoneId,CancellationToken ct);
    Task<EnterpriseReportDto> ReportAsync(string period,CancellationToken ct);
    Task<EnterpriseSettingsDto> SettingsAsync(CancellationToken ct);
    Task<EnterpriseSettingsDto> UpdateSettingsAsync(EnterpriseSettingsDto request,CancellationToken ct);
    Task<EnterprisePage<EnterpriseAuditDto>> AuditLogsAsync(int page,int pageSize,string? user,string? status,DateTime? from,DateTime? to,CancellationToken ct);
    Task<IReadOnlyList<EnterpriseAuditDto>> AuditLogsForExportAsync(string? user,string? status,DateTime? from,DateTime? to,CancellationToken ct);
    Task<IReadOnlyList<EnterpriseMapZoneDto>> MapZonesAsync(CancellationToken ct);
    Task<EnterpriseMapSummaryDto?> MapZoneSummaryAsync(Guid id,CancellationToken ct);
}
