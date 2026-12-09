using MDMS.Application.DTOs;

namespace MDMS.Application.Abstractions;

public interface IEndUserService
{
    Task<UserDashboardDto> DashboardAsync(CancellationToken ct);
    Task<PagedResult<BillListItemDto>> BillsAsync(int page,int pageSize,string? status,CancellationToken ct);
    Task<BillDetailsDto?> BillAsync(Guid id,CancellationToken ct);
    Task<MeterDataDto> MeterDataAsync(DateTime fromUtc,DateTime toUtc,string period,CancellationToken ct);
    Task<ConsumptionSeriesDto> ConsumptionAsync(string period,DateTime? fromUtc,DateTime? toUtc,CancellationToken ct);
    Task<IReadOnlyList<UserAlertDto>> AlertsAsync(string? filter,CancellationToken ct);
    Task<bool> MarkAlertReadAsync(Guid id,CancellationToken ct);
    Task MarkAllAlertsReadAsync(CancellationToken ct);
    Task<UserProfileDto> ProfileAsync(CancellationToken ct);
    Task<UserProfileDto> UpdateProfileAsync(ProfileUpdateRequest request,CancellationToken ct);
    Task<NotificationPreferencesDto> NotificationPreferencesAsync(CancellationToken ct);
    Task<NotificationPreferencesDto> UpdateNotificationPreferencesAsync(NotificationPreferencesUpdateRequest request,CancellationToken ct);
    Task ChangePasswordAsync(string currentPassword,string newPassword,CancellationToken ct);
}
