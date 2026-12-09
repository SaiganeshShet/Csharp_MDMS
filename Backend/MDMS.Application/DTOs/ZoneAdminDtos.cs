namespace MDMS.Application.DTOs;

public sealed record ZoneDashboardDto(int ActiveMeters,decimal AverageThisMonth,decimal AveragePreviousMonth,int PendingAlerts);
public sealed record ZoneMeterDto(Guid Id,string MeterNumber,string OwnerName,string OwnerEmail,string Status,decimal? LastReadingKwh,DateTime? LastReadingUtc);
public sealed record ZoneMeterDetailsDto(Guid Id,string MeterNumber,Guid OwnerId,string OwnerName,string OwnerEmail,string? Phone,string Address,string Status,DateTime InstalledDate,string TariffCategory,decimal? LastReadingKwh,DateTime? LastReadingUtc,IReadOnlyList<MeterReadingDto> Readings);
public sealed record ZoneCustomerDto(Guid Id,string FullName,string Email,string? Phone,int MeterCount,string Status);
public sealed record ZoneCustomerDetailsDto(Guid Id,string FullName,string Email,string? Phone,string Status,IReadOnlyList<ZoneMeterDto> Meters);
public sealed record ZoneAlertDto(Guid Id,string Type,string Severity,string Status,string MeterNumber,DateTime CreatedUtc);
public sealed record ZoneSettingsDto(decimal HighConsumptionThresholdKwh,decimal LowConsumptionThresholdKwh,int AbnormalReadingFrequencyPerDay,int InactiveMeterDays,bool EmailNotificationsEnabled,bool SmsNotificationsEnabled,bool InAppNotificationsEnabled);
public sealed record ZoneReportDto(string ZoneName,string? MeterNumber,string[] Labels,decimal[] Values,decimal TotalKwh,decimal AverageKwh,int MeterCount);
public sealed record ZoneMeterWriteRequest(string MeterNumber,Guid OwnerId,string Address,DateTime InstalledDate,string TariffCategory);
public sealed record ZoneCustomerWriteRequest(string FullName,string Email,string? Phone);
public sealed record ZoneBulkOutcome(Guid Id,string Record,string Outcome,string? Detail);
public sealed record ZonePage<T>(IReadOnlyList<T> Items,int Page,int PageSize,int TotalCount);
