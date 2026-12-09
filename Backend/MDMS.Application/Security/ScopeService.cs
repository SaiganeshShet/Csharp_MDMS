using MDMS.Application.Abstractions;
using MDMS.Application.Exceptions;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Security;

/// <summary>
/// Applies server-derived role and zone/customer scope validated against persistence.
/// </summary>
public sealed class ScopeService(
    ICurrentUser currentUser,
    IUserScopeLookup userScopeLookup) : IScopeService
{
    public async Task<ScopeContext> GetScopeAsync(CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            throw new UnauthenticatedException();
        }

        var record = await userScopeLookup.GetUserScopeAsync(currentUser.UserId.Value, cancellationToken);
        if (record is null)
        {
            throw new UnauthenticatedException("Authenticated user account was not found.");
        }

        if (record.Status != UserStatus.Active)
        {
            throw new ForbiddenException("Account is deactivated.");
        }

        if (currentUser.Role.HasValue && currentUser.Role.Value != record.Role)
        {
            throw new ForbiddenException("Token role does not match database role.");
        }

        if (record.Role == UserRole.EnterpriseAdmin)
        {
            return new ScopeContext(record.UserId, UserRole.EnterpriseAdmin, Array.Empty<Guid>());
        }

        if (record.Role == UserRole.ZoneAdmin)
        {
            var zoneIds = BuildZoneAdminScope(record);
            if (zoneIds.Count == 0)
            {
                throw new ForbiddenException("ZoneAdmin has no assigned zone.");
            }

            if (currentUser.ZoneId.HasValue && !zoneIds.Contains(currentUser.ZoneId.Value))
            {
                throw new ForbiddenException("Token zone scope does not match database assignment.");
            }

            return new ScopeContext(record.UserId, UserRole.ZoneAdmin, zoneIds);
        }

        var endUserZones = record.AssignedZoneId.HasValue
            ? new[] { record.AssignedZoneId.Value }
            : Array.Empty<Guid>();

        return new ScopeContext(record.UserId, UserRole.EndUser, endUserZones);
    }

    public IQueryable<Zone> FilterZones(IQueryable<Zone> query, ScopeContext scope) => scope.Role switch
    {
        UserRole.EnterpriseAdmin => query,
        UserRole.ZoneAdmin => query.Where(z => scope.AllowedZoneIds.Contains(z.Id)),
        UserRole.EndUser => query.Where(z => z.Meters.Any(m => m.OwnerId == scope.UserId)),
        _ => query.Where(_ => false)
    };

    public IQueryable<Meter> FilterMeters(IQueryable<Meter> query, ScopeContext scope) => scope.Role switch
    {
        UserRole.EnterpriseAdmin => query,
        UserRole.ZoneAdmin => query.Where(m => scope.AllowedZoneIds.Contains(m.ZoneId)),
        UserRole.EndUser => query.Where(m => m.OwnerId == scope.UserId),
        _ => query.Where(_ => false)
    };

    public IQueryable<MeterReading> FilterMeterReadings(IQueryable<MeterReading> query, ScopeContext scope) => scope.Role switch
    {
        UserRole.EnterpriseAdmin => query,
        UserRole.ZoneAdmin => query.Where(r => scope.AllowedZoneIds.Contains(r.Meter.ZoneId)),
        UserRole.EndUser => query.Where(r => r.Meter.OwnerId == scope.UserId),
        _ => query.Where(_ => false)
    };

    public IQueryable<Bill> FilterBills(IQueryable<Bill> query, ScopeContext scope) => scope.Role switch
    {
        UserRole.EnterpriseAdmin => query,
        UserRole.ZoneAdmin => query.Where(b => scope.AllowedZoneIds.Contains(b.Meter.ZoneId)),
        UserRole.EndUser => query.Where(b => b.CustomerId == scope.UserId),
        _ => query.Where(_ => false)
    };

    public IQueryable<Alert> FilterAlerts(IQueryable<Alert> query, ScopeContext scope) => scope.Role switch
    {
        UserRole.EnterpriseAdmin => query,
        UserRole.ZoneAdmin => query.Where(a => scope.AllowedZoneIds.Contains(a.ZoneId)),
        _ => query.Where(_ => false)
    };

    public IQueryable<ApplicationUser> FilterCustomers(IQueryable<ApplicationUser> query, ScopeContext scope) => scope.Role switch
    {
        UserRole.EnterpriseAdmin => query,
        UserRole.ZoneAdmin => query.Where(u => u.ZoneId.HasValue && scope.AllowedZoneIds.Contains(u.ZoneId.Value)),
        UserRole.EndUser => query.Where(u => u.Id == scope.UserId),
        _ => query.Where(_ => false)
    };

    public void EnsureZoneAccess(ScopeContext scope, Guid zoneId)
    {
        if (scope.IsEnterpriseAdmin)
        {
            return;
        }

        if (scope.IsZoneAdmin && scope.AllowedZoneIds.Contains(zoneId))
        {
            return;
        }

        throw new ForbiddenException("You do not have permission to access this zone.");
    }

    public void EnsureMeterAccess(ScopeContext scope, Guid meterOwnerId, Guid meterZoneId)
    {
        if (scope.IsEnterpriseAdmin)
        {
            return;
        }

        if (scope.IsZoneAdmin && scope.AllowedZoneIds.Contains(meterZoneId))
        {
            return;
        }

        if (scope.IsEndUser && meterOwnerId == scope.UserId)
        {
            return;
        }

        throw new ForbiddenException("You do not have permission to access this meter.");
    }

    public void EnsureCustomerAccess(ScopeContext scope, Guid customerId, Guid? customerZoneId)
    {
        if (scope.IsEnterpriseAdmin)
        {
            return;
        }

        if (scope.IsZoneAdmin && customerZoneId.HasValue && scope.AllowedZoneIds.Contains(customerZoneId.Value))
        {
            return;
        }

        if (scope.IsEndUser && customerId == scope.UserId)
        {
            return;
        }

        throw new ForbiddenException("You do not have permission to access this customer.");
    }

    private static IReadOnlyCollection<Guid> BuildZoneAdminScope(UserScopeRecord record)
    {
        var zones = new HashSet<Guid>(record.AdministeredZoneIds);
        if (record.AssignedZoneId.HasValue)
        {
            zones.Add(record.AssignedZoneId.Value);
        }

        return zones.ToArray();
    }
}
