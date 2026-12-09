using MDMS.Application.DTOs.Reads;

namespace MDMS.Application.Abstractions;

public interface IReadService
{
    Task<PagedResult<ReadRecordDto>> ListAsync(string resource, ReadQuery query, CancellationToken cancellationToken);
    Task<ReadRecordDto?> GetAsync(string resource, Guid id, CancellationToken cancellationToken);
    Task<ReadRecordDto?> GetSettingAsync(string setting, CancellationToken cancellationToken);
    Task<DashboardDto> DashboardAsync(string role, CancellationToken cancellationToken);
    Task<ConsumptionDto> ConsumptionAsync(string period, DateTime? from, DateTime? to, Guid? meterId, CancellationToken cancellationToken);
    Task<ZoneSummaryDto?> ZoneSummaryAsync(Guid zoneId, CancellationToken cancellationToken);
}
