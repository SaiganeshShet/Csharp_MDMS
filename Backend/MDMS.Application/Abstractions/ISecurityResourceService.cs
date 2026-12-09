using MDMS.Application.DTOs;

namespace MDMS.Application.Abstractions;

public interface ISecurityResourceService
{
    Task<ZoneDto?> ZoneAsync(Guid actorId,bool enterprise,Guid zoneId,CancellationToken ct);
    Task<ZoneDto?> UpdateZoneAsync(Guid actorId,bool enterprise,Guid zoneId,ZoneWriteRequest request,CancellationToken ct);
    Task<MeterDto?> MeterAsync(Guid actorId,bool enterprise,Guid meterId,CancellationToken ct);
    Task<MeterDto?> CreateMeterAsync(Guid actorId,bool enterprise,MeterWriteRequest request,CancellationToken ct);
    Task<MeterDto?> UpdateMeterAsync(Guid actorId,bool enterprise,Guid meterId,MeterWriteRequest request,CancellationToken ct);
    Task<CustomerDto?> CustomerAsync(Guid actorId,bool enterprise,Guid customerId,CancellationToken ct);
    Task<CustomerDto> CreateCustomerAsync(Guid actorId,CustomerWriteRequest request,CancellationToken ct);
    Task<CustomerDto?> UpdateCustomerAsync(Guid actorId,bool enterprise,Guid customerId,CustomerWriteRequest request,CancellationToken ct);
    Task<BillDto?> BillAsync(Guid actorId,Guid billId,CancellationToken ct);
    Task<MeterDto?> OwnedMeterAsync(Guid actorId,Guid meterId,CancellationToken ct);
}
