using System.Security.Claims;
using MDMS.Application.Exceptions;
using MDMS.Application.Security;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Queries;

public sealed class ScopeService(IHttpContextAccessor accessor, MdmsDbContext db) : IScopeService
{
    public async Task<ScopeContext> GetScopeAsync(CancellationToken ct = default)
    {
        var principal=accessor.HttpContext?.User;
        var rawId=principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal?.FindFirstValue("sub");
        if(!Guid.TryParse(rawId,out var id)||principal?.Identity?.IsAuthenticated!=true) throw new ForbiddenException("Authentication is required.");
        var user=await db.Users.AsNoTracking().Where(u=>u.Id==id).Select(u=>new {u.Id,u.Role,u.Status,u.ZoneId}).SingleOrDefaultAsync(ct);
        if(user is null||user.Status!=UserStatus.Active) throw new ForbiddenException("Account is unavailable.");
        var zones=user.Role==UserRole.EnterpriseAdmin?Array.Empty<Guid>():await db.Zones.AsNoTracking().Where(z=>z.AdminUserId==id||user.ZoneId==z.Id).Select(z=>z.Id).ToArrayAsync(ct);
        return new ScopeContext(id,user.Role,zones);
    }
    public IQueryable<Zone> FilterZones(IQueryable<Zone> q,ScopeContext s)=>s.IsEnterpriseAdmin?q:s.IsZoneAdmin?q.Where(z=>s.AllowedZoneIds.Contains(z.Id)):q.Where(z=>z.Meters.Any(m=>m.OwnerId==s.UserId));
    public IQueryable<Meter> FilterMeters(IQueryable<Meter> q,ScopeContext s)=>s.IsEnterpriseAdmin?q:s.IsZoneAdmin?q.Where(m=>s.AllowedZoneIds.Contains(m.ZoneId)):q.Where(m=>m.OwnerId==s.UserId);
    public IQueryable<MeterReading> FilterMeterReadings(IQueryable<MeterReading> q,ScopeContext s)=>s.IsEnterpriseAdmin?q:s.IsZoneAdmin?q.Where(r=>s.AllowedZoneIds.Contains(r.Meter.ZoneId)):q.Where(r=>r.Meter.OwnerId==s.UserId);
    public IQueryable<Bill> FilterBills(IQueryable<Bill> q,ScopeContext s)=>s.IsEnterpriseAdmin?q:s.IsZoneAdmin?q.Where(b=>s.AllowedZoneIds.Contains(b.Meter.ZoneId)):q.Where(b=>b.CustomerId==s.UserId);
    public IQueryable<Alert> FilterAlerts(IQueryable<Alert> q,ScopeContext s)=>s.IsEnterpriseAdmin?q:s.IsZoneAdmin?q.Where(a=>s.AllowedZoneIds.Contains(a.ZoneId)):q.Where(_=>false);
    public IQueryable<ApplicationUser> FilterCustomers(IQueryable<ApplicationUser> q,ScopeContext s)=>s.IsEnterpriseAdmin?q:s.IsZoneAdmin?q.Where(u=>u.ZoneId.HasValue&&s.AllowedZoneIds.Contains(u.ZoneId.Value)):q.Where(u=>u.Id==s.UserId);
    public void EnsureZoneAccess(ScopeContext s,Guid id){if(!s.IsEnterpriseAdmin&&(!s.IsZoneAdmin||!s.AllowedZoneIds.Contains(id)))throw new ForbiddenException("Zone access denied.");}
    public void EnsureCustomerAccess(ScopeContext s,Guid customerId,Guid? zoneId){if(s.IsEnterpriseAdmin)return;if(s.IsZoneAdmin&&zoneId.HasValue&&s.AllowedZoneIds.Contains(zoneId.Value))return;if(s.IsEndUser&&s.UserId==customerId)return;throw new ForbiddenException("Customer access denied.");}
}
