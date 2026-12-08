using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Writes;

public sealed record ZoneWrite(string Name,string Location,string Pincode,string? Description,decimal? Latitude,decimal? Longitude,string AdminName,string AdminEmail,string? AdminPhone,uint? RowVersion);
public sealed record CustomerWrite(string FullName,string Email,string? Phone,uint? RowVersion);
public sealed record MeterWrite(string MeterNumber,Guid OwnerId,Guid ZoneId,DateTime InstalledDate,string TariffCategory,string Address,uint? RowVersion);
public sealed record UserWrite(string FullName,string? Phone,UserRole Role,Guid? ZoneId,UserStatus? Status,uint RowVersion);
public sealed record StatusWrite(string Status,uint RowVersion);
public sealed record ProfileWrite(string FullName,string? Phone,uint? RowVersion);
public sealed record ZoneSettingsWrite(decimal HighConsumptionThresholdKwh,decimal LowConsumptionThresholdKwh,int AbnormalReadingFrequencyPerDay,int InactiveMeterDays,bool EmailNotificationsEnabled,bool SmsNotificationsEnabled,bool InAppNotificationsEnabled,DateTime UpdatedUtc);
public sealed record EnterpriseSettingsWrite(int DataRetentionDays,int AutoLogoutMinutes,int AuditRetentionDays,string TimeZone,string DefaultLanguage,string Currency,bool DefaultEmailNotificationsEnabled,bool DefaultSmsNotificationsEnabled,bool DefaultInAppNotificationsEnabled,DateTime UpdatedUtc);
public sealed record NotificationPreferencesWrite(bool EmailEnabled,bool SmsEnabled,uint? RowVersion);
public sealed record NotificationReadWrite(uint RowVersion);
public sealed record ChangePasswordWrite(string CurrentPassword,string NewPassword);
public sealed record WriteResultDto(Guid Id,string Resource,string Status,int? AffectedMeters=null,uint? RowVersion=null);
public sealed record ZoneDeactivationImpactDto(Guid ZoneId,int AffectedMeterCount);
