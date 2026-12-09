namespace MDMS.Application.DTOs;

public sealed record EnterpriseDashboardDto(int ZoneCount,int MeterCount,int CriticalAlertCount,IReadOnlyList<ZoneConsumptionDto> ConsumptionByZone,IReadOnlyList<EnterpriseAlertDto> RecentCriticalAlerts);
public sealed record ZoneConsumptionDto(Guid ZoneId,string ZoneName,decimal ConsumptionKwh);
public sealed record EnterpriseZoneDto(Guid Id,string Name,string Location,string Pincode,string? Description,decimal? Latitude,decimal? Longitude,Guid AdminUserId,string AdminName,string AdminEmail,int CustomerCount,int MeterCount,string Status,uint RowVersion);
public sealed record EnterpriseZoneDetailsDto(EnterpriseZoneDto Zone,IReadOnlyList<EnterpriseMeterDto> Meters,IReadOnlyList<EnterpriseUserDto> Users);
public sealed record EnterpriseMeterDto(Guid Id,string MeterNumber,string OwnerName,string OwnerEmail,string ZoneName,string Status,decimal? LastReadingKwh,DateTime? LastReadingUtc);
public sealed record EnterpriseUserDto(Guid Id,string FullName,string Email,string? Phone,string Role,string? ZoneName,Guid? ZoneId,string Status,DateTime CreatedUtc);
public sealed record EnterpriseAlertDto(Guid Id,string ZoneName,string? MeterNumber,string Type,string Severity,string Status,DateTime CreatedUtc);
public sealed record EnterpriseAuditDto(Guid Id,DateTime TimestampUtc,string User,string Action,string Resource,string Outcome,string? ResourceId);
public sealed record EnterpriseSettingsDto(int DataRetentionDays,int AutoLogoutMinutes,int AuditRetentionDays,string TimeZone,string DefaultLanguage,string Currency,bool DefaultEmailNotificationsEnabled,bool DefaultSmsNotificationsEnabled,bool DefaultInAppNotificationsEnabled);
public sealed record EnterpriseReportDto(string[] Labels,string[] ZoneNames,decimal[][] Values,decimal TotalKwh);
public sealed record EnterpriseUserCountsDto(int Year,string[] Labels,int[] Active,int[] Deactivated);
public sealed record EnterpriseZoneWriteRequest(string Name,string Location,string Pincode,string? Description,decimal? Latitude,decimal? Longitude,Guid AdminUserId,string? AdminFullName=null,string? AdminEmail=null);
public sealed record EnterpriseUserWriteRequest(string FullName,string Email,string? Phone,string Role,Guid? ZoneId);
public sealed record EnterprisePage<T>(IReadOnlyList<T> Items,int Page,int PageSize,int TotalCount);
public sealed record EnterpriseMapZoneDto(Guid Id,string Name,string Location,decimal? Latitude,decimal? Longitude);
public sealed record EnterpriseMapSummaryDto(Guid Id,string Name,int CustomerCount,decimal MonthlyConsumptionKwh,int CriticalAlertCount);
