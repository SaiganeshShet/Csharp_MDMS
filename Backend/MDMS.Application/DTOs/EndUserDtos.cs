namespace MDMS.Application.DTOs;

public sealed record PagedResult<T>(IReadOnlyList<T> Items,int Page,int PageSize,int TotalCount);
public sealed record UserDashboardDto(string FullName,string? ZoneName,decimal TodayConsumptionKwh,decimal? CurrentBillAmount,
    DateTime? CurrentBillDueDate,decimal OutstandingBalance,decimal? LastPaymentAmount,DateTime? LastPaymentDate,
    DateTime? LastSyncedUtc,string? SourceMeterNumber,string TimeZoneId);
public sealed record BillListItemDto(Guid Id,string Month,decimal Amount,DateTime DueDate,string Status,DateTime? PaidOn);
public sealed record BillDayDto(DateTime Date,decimal Reading,decimal Consumption,decimal Cost);
public sealed record BillDetailsDto(Guid Id,string Month,decimal Amount,DateTime DueDate,string Status,DateTime? PaidOn,
    string MeterNumber,string ZoneName,IReadOnlyList<BillDayDto> BillDays);
public sealed record ConsumptionSeriesDto(string Period,IReadOnlyList<string> Labels,IReadOnlyList<decimal> Values);
public sealed record MeterReadingDto(DateTime TimestampUtc,decimal Reading,decimal Difference,string? Notes);
public sealed record MeterDataDto(string MeterNumber,string ZoneName,DateTime FromUtc,DateTime ToUtc,string Period,
    IReadOnlyList<string> Labels,IReadOnlyList<decimal> CurrentValues,IReadOnlyList<decimal> PreviousValues,
    IReadOnlyList<MeterReadingDto> Readings);
public sealed record UserAlertDto(Guid Id,string Type,string Message,string Severity,bool IsRead,DateTime CreatedUtc,string? RelatedResource);
public sealed record UserProfileDto(Guid Id,string FullName,string Email,string? Phone);
public sealed record ProfileUpdateRequest(string FullName,string Email,string? Phone);
public sealed record NotificationPreferencesDto(bool EmailEnabled,bool SmsEnabled);
public sealed record NotificationPreferencesUpdateRequest(bool EmailEnabled,bool SmsEnabled);
public sealed record ChangePasswordRequest(string CurrentPassword,string NewPassword);
