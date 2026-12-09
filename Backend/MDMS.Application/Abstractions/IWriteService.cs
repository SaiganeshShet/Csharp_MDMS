using MDMS.Application.DTOs.Writes;

namespace MDMS.Application.Abstractions;

public interface IWriteService
{
    Task<WriteResultDto> CreateZoneAsync(ZoneWrite request,CancellationToken ct);
    Task<WriteResultDto> UpdateZoneAsync(Guid id,ZoneWrite request,CancellationToken ct);
    Task<WriteResultDto> SetZoneStatusAsync(Guid id,StatusWrite request,CancellationToken ct);
    Task<ZoneDeactivationImpactDto> GetZoneDeactivationImpactAsync(Guid id,CancellationToken ct);
    Task<WriteResultDto> CreateCustomerAsync(CustomerWrite request,CancellationToken ct);
    Task<WriteResultDto> UpdateCustomerAsync(Guid id,CustomerWrite request,CancellationToken ct);
    Task<WriteResultDto> SetCustomerStatusAsync(Guid id,StatusWrite request,CancellationToken ct);
    Task<WriteResultDto> CreateMeterAsync(MeterWrite request,CancellationToken ct);
    Task<WriteResultDto> UpdateMeterAsync(Guid id,MeterWrite request,CancellationToken ct);
    Task<WriteResultDto> SetMeterStatusAsync(Guid id,StatusWrite request,CancellationToken ct);
    Task<WriteResultDto> UpdateUserAsync(Guid id,UserWrite request,CancellationToken ct);
    Task<WriteResultDto> SetUserStatusAsync(Guid id,StatusWrite request,CancellationToken ct);
    Task<WriteResultDto> UpdateProfileAsync(ProfileWrite request,CancellationToken ct);
    Task<WriteResultDto> ChangePasswordAsync(ChangePasswordWrite request,CancellationToken ct);
    Task<WriteResultDto> UpdateZoneSettingsAsync(ZoneSettingsWrite request,CancellationToken ct);
    Task<WriteResultDto> UpdateEnterpriseSettingsAsync(EnterpriseSettingsWrite request,CancellationToken ct);
    Task<WriteResultDto> UpdateNotificationPreferencesAsync(NotificationPreferencesWrite request,CancellationToken ct);
    Task<WriteResultDto> MarkNotificationReadAsync(Guid id,NotificationReadWrite request,CancellationToken ct);
    Task<int> MarkAllNotificationsReadAsync(CancellationToken ct);
}
