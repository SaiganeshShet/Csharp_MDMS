using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Security;

public sealed record ScopeContext(Guid UserId, UserRole Role, IReadOnlyCollection<Guid> AllowedZoneIds)
{
    public bool IsEnterpriseAdmin => Role == UserRole.EnterpriseAdmin;
    public bool IsZoneAdmin => Role == UserRole.ZoneAdmin;
    public bool IsEndUser => Role == UserRole.EndUser;
}

public interface IScopeService
{
    Task<ScopeContext> GetScopeAsync(CancellationToken cancellationToken = default);
    IQueryable<Zone> FilterZones(IQueryable<Zone> query, ScopeContext scope);
    IQueryable<Meter> FilterMeters(IQueryable<Meter> query, ScopeContext scope);
    IQueryable<MeterReading> FilterMeterReadings(IQueryable<MeterReading> query, ScopeContext scope);
    IQueryable<Bill> FilterBills(IQueryable<Bill> query, ScopeContext scope);
    IQueryable<Alert> FilterAlerts(IQueryable<Alert> query, ScopeContext scope);
    IQueryable<ApplicationUser> FilterCustomers(IQueryable<ApplicationUser> query, ScopeContext scope);
    void EnsureZoneAccess(ScopeContext scope, Guid zoneId);
    void EnsureCustomerAccess(ScopeContext scope, Guid customerId, Guid? customerZoneId);
}
