using MDMS.Application.Abstractions;
using MDMS.Application.DTOs.Reads;
using MDMS.Application.Exceptions;
using MDMS.Application.Security;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Queries;

public sealed class ReadService(MdmsDbContext db, IScopeService scopes) : IReadService
{
    public async Task<PagedResult<ReadRecordDto>> ListAsync(string resource, ReadQuery q, CancellationToken ct)
    {
        var scope = await scopes.GetScopeAsync(ct);
        var page = Math.Max(1, q.Page); var size = Math.Clamp(q.PageSize, 1, 200);
        IQueryable<ReadRecordDto> rows = resource.ToLowerInvariant() switch
        {
            "zones" or "map/zones" => scopes.FilterZones(db.Zones.AsNoTracking(), scope).Select(z => new ReadRecordDto(z.Id,"zone",z.Name){Status=z.Status.ToString(),Location=z.Location,Description=z.Description,Version=z.RowVersion}),
            "customers" => scopes.FilterCustomers(db.Users.AsNoTracking(), scope).Where(u=>u.Role==UserRole.EndUser).Select(u => new ReadRecordDto(u.Id,"user",u.FullName){Status=u.Status.ToString(),ZoneId=u.ZoneId,Email=u.Email,Role=u.Role.ToString(),Description=u.Phone,Version=u.RowVersion}),
            "users" => (scope.IsEnterpriseAdmin?db.Users.AsNoTracking():db.Users.AsNoTracking().Where(u=>u.Id==scope.UserId)).Select(u=>new ReadRecordDto(u.Id,"user",u.FullName){Status=u.Status.ToString(),ZoneId=u.ZoneId,Email=u.Email,Role=u.Role.ToString(),Version=u.RowVersion}),
            "meters" => scopes.FilterMeters(db.Meters.AsNoTracking(), scope).Select(m => new ReadRecordDto(m.Id,"meter",m.MeterNumber){Status=m.Status.ToString(),ZoneId=m.ZoneId,OwnerId=m.OwnerId,Email=m.Owner.Email,Location=m.Address,Number=m.MeterNumber,Value=m.LastReadingKwh,Date=m.InstalledDate,Month=m.TariffCategory,Version=m.RowVersion}),
            "bills" => scopes.FilterBills(db.Bills.AsNoTracking(), scope).Select(b => new ReadRecordDto(b.Id,"bill",b.Month){Status=b.Status.ToString(),ZoneId=b.Meter.ZoneId,OwnerId=b.CustomerId,Amount=b.Amount,Month=b.Month,Date=b.DueDate}),
            "alerts" => scopes.FilterAlerts(db.Alerts.AsNoTracking(), scope).Select(a => new ReadRecordDto(a.Id,"alert",a.Type){Status=a.Status.ToString(),ZoneId=a.ZoneId,Severity=a.Severity.ToString(),Date=a.CreatedUtc,OwnerId=a.MeterId}),
            "notifications" => db.Notifications.AsNoTracking().Where(n=>n.RecipientUserId==scope.UserId).Select(n=>new ReadRecordDto(n.Id,"notification",n.Type){IsRead=n.IsRead,Date=n.CreatedUtc,Description=n.Message,Version=n.RowVersion}),
            "audit-logs" => db.AuditLogs.AsNoTracking().Where(a=>scope.IsEnterpriseAdmin || a.ActorUserId==scope.UserId).Select(a=>new ReadRecordDto(a.Id,"audit",a.Action){Status=a.Outcome,OwnerId=a.ActorUserId,Location=a.Resource,Date=a.TimestampUtc,Description=a.Metadata}),
            _ when resource.StartsWith("readings:",StringComparison.OrdinalIgnoreCase) => Readings(resource, scope),
            _ => throw new NotFoundException($"Unknown read resource '{resource}'.")
        };
        rows = Filter(rows, q, scope);
        var total = await rows.CountAsync(ct);
        rows = ApplySort(rows, q.Sort, q.SortDir);
        var items = await rows.Skip((page-1)*size).Take(size).ToListAsync(ct);
        return new PagedResult<ReadRecordDto>(items,page,size,total);
    }

    private IQueryable<ReadRecordDto> Readings(string resource, ScopeContext scope)
    {
        if (!Guid.TryParse(resource.AsSpan("readings:".Length), out var id)) throw new ValidationException("Invalid meter id.");
        return scopes.FilterMeterReadings(db.MeterReadings.AsNoTracking(),scope).Where(r=>r.MeterId==id)
            .Select(r=>new ReadRecordDto(r.Id,"reading",r.Timestamp.ToString()){Date=r.Timestamp,Value=r.ValueKwh});
    }

    private static IQueryable<ReadRecordDto> Filter(IQueryable<ReadRecordDto> rows, ReadQuery q, ScopeContext scope)
    {
        if (q.Id.HasValue) rows=rows.Where(x=>x.Id==q.Id.Value);
        if (!string.IsNullOrWhiteSpace(q.Search)) rows=rows.Where(x=>x.Name.Contains(q.Search));
        if (!string.IsNullOrWhiteSpace(q.Status)) rows=rows.Where(x=>x.Status==q.Status);
        if (!string.IsNullOrWhiteSpace(q.Zone) && Guid.TryParse(q.Zone,out var zone)) rows=rows.Where(x=>x.ZoneId==zone);
        if (!string.IsNullOrWhiteSpace(q.Role)) rows=rows.Where(x=>x.Role==q.Role);
        if (!string.IsNullOrWhiteSpace(q.Location)) rows=rows.Where(x=>x.Location!=null&&x.Location.Contains(q.Location));
        if (!string.IsNullOrWhiteSpace(q.Severity)) rows=rows.Where(x=>x.Severity==q.Severity);
        if (q.Meter.HasValue) rows=rows.Where(x=>x.OwnerId==q.Meter);
        if (q.Month is not null) rows=rows.Where(x=>x.Month==q.Month);
        if (q.Amount.HasValue) rows=rows.Where(x=>x.Amount==q.Amount);
        if (q.DueDate.HasValue) rows=rows.Where(x=>x.Date==q.DueDate);
        if (q.User.HasValue) rows=rows.Where(x=>x.OwnerId==q.User);
        if (q.Action is not null) rows=rows.Where(x=>x.Name==q.Action);
        if (q.Resource is not null) rows=rows.Where(x=>x.Location==q.Resource);
        if (q.From.HasValue) rows=rows.Where(x=>x.Date>=q.From);
        if (q.To.HasValue) rows=rows.Where(x=>x.Date<=q.To);
        return rows;
    }

    private static IQueryable<ReadRecordDto> ApplySort(IQueryable<ReadRecordDto> rows,string? sort,string direction)
    {
        var desc=direction.Equals("desc",StringComparison.OrdinalIgnoreCase);
        // Explicit allow-list; unknown keys use stable name ordering.
        return (sort?.ToLowerInvariant(),desc) switch
        {
            ("date",false)=>rows.OrderBy(x=>x.Date), ("date",true)=>rows.OrderByDescending(x=>x.Date),
            ("status",false)=>rows.OrderBy(x=>x.Status), ("status",true)=>rows.OrderByDescending(x=>x.Status),
            ("amount",false)=>rows.OrderBy(x=>x.Amount), ("amount",true)=>rows.OrderByDescending(x=>x.Amount),
            ("location",false)=>rows.OrderBy(x=>x.Location), ("location",true)=>rows.OrderByDescending(x=>x.Location),
            (_,true)=>rows.OrderByDescending(x=>x.Name), _=>rows.OrderBy(x=>x.Name)
        };
    }

    public async Task<ReadRecordDto?> GetAsync(string resource, Guid id, CancellationToken ct)
    {
        var scope=await scopes.GetScopeAsync(ct);
        if(resource.Equals("customers",StringComparison.OrdinalIgnoreCase))
        {
            var customer=await scopes.FilterCustomers(db.Users.AsNoTracking(),scope)
                .Where(u=>u.Id==id&&u.Role==UserRole.EndUser)
                .Select(u=>new {u.Id,u.FullName,u.Status,u.ZoneId,u.Email,u.Role,u.Phone,u.RowVersion})
                .SingleOrDefaultAsync(ct);
            if(customer is null)return null;
            var meters=await scopes.FilterMeters(db.Meters.AsNoTracking(),scope).Where(m=>m.OwnerId==id)
                .Select(m=>new ReadRecordDto(m.Id,"meter",m.MeterNumber){Status=m.Status.ToString(),ZoneId=m.ZoneId,Number=m.MeterNumber,Value=m.LastReadingKwh,Version=m.RowVersion})
                .ToListAsync(ct);
            return new ReadRecordDto(customer.Id,"user",customer.FullName)
            {Status=customer.Status.ToString(),ZoneId=customer.ZoneId,Email=customer.Email,Role=customer.Role.ToString(),Description=customer.Phone,Version=customer.RowVersion,Children=meters};
        }
        if(resource.Equals("bills",StringComparison.OrdinalIgnoreCase))
        {
            var bill=await scopes.FilterBills(db.Bills.AsNoTracking(),scope).Include(b=>b.Meter).Include(b=>b.BillDays)
                .SingleOrDefaultAsync(b=>b.Id==id,ct);
            if(bill is null)return null;
            return new ReadRecordDto(bill.Id,"bill",bill.Month)
            {Status=bill.Status.ToString(),ZoneId=bill.Meter.ZoneId,OwnerId=bill.CustomerId,Amount=bill.Amount,Month=bill.Month,Date=bill.DueDate,
                Children=bill.BillDays.OrderBy(d=>d.Date).Select(d=>new ReadRecordDto(d.Id,"bill-day",d.Date.ToString()){Amount=d.Cost,Date=d.Date,Value=d.Consumption}).ToList()};
        }
        var q = new ReadQuery(PageSize:1, Id:id);
        var rows = await ListAsync(resource,q,ct);
        return rows.Items.FirstOrDefault(x=>x.Id==id);
    }

    public async Task<ReadRecordDto?> GetSettingAsync(string setting,CancellationToken ct)
    {
        var scope=await scopes.GetScopeAsync(ct);
        if(setting.Equals("enterprise",StringComparison.OrdinalIgnoreCase))
        {
            if(!scope.IsEnterpriseAdmin) throw new ForbiddenException("Enterprise settings require EnterpriseAdmin.");
            return await db.EnterpriseSettings.AsNoTracking().Select(s=>new ReadRecordDto(s.Id,"enterprise-settings","Enterprise"){Date=s.UpdatedUtc,Description=$"Retention={s.DataRetentionDays}; Logout={s.AutoLogoutMinutes}; TimeZone={s.TimeZone}; Language={s.DefaultLanguage}; Currency={s.Currency}"}).FirstOrDefaultAsync(ct);
        }
        if(setting.Equals("zone",StringComparison.OrdinalIgnoreCase))
        {
            if(!scope.IsZoneAdmin) throw new ForbiddenException("Zone settings require ZoneAdmin.");
            return await db.ZoneSettings.AsNoTracking().Where(s=>scope.AllowedZoneIds.Contains(s.ZoneId)).Select(s=>new ReadRecordDto(s.Id,"zone-settings",s.Zone.Name){ZoneId=s.ZoneId,Date=s.UpdatedUtc,Description=$"High={s.HighConsumptionThresholdKwh}; Low={s.LowConsumptionThresholdKwh}"}).FirstOrDefaultAsync(ct);
        }
        if(setting.Equals("profile",StringComparison.OrdinalIgnoreCase)) return await db.Users.AsNoTracking().Where(u=>u.Id==scope.UserId).Select(u=>new ReadRecordDto(u.Id,"profile",u.FullName){Status=u.Status.ToString(),ZoneId=u.ZoneId,Email=u.Email,Role=u.Role.ToString(),Version=u.RowVersion}).FirstOrDefaultAsync(ct);
        if(setting.Equals("notification-preferences",StringComparison.OrdinalIgnoreCase)) return await db.UserNotificationPreferences.AsNoTracking().Where(p=>p.UserId==scope.UserId).Select(p=>new ReadRecordDto(p.Id,"notification-preferences","Notification preferences"){Description=$"Email={p.EmailEnabled}; SMS={p.SmsEnabled}",Version=p.RowVersion}).FirstOrDefaultAsync(ct);
        throw new NotFoundException("Unknown setting.");
    }

    public async Task<DashboardDto> DashboardAsync(string role,CancellationToken ct)
    {
        var scope=await scopes.GetScopeAsync(ct);
        if ((role.Equals("enterprise",StringComparison.OrdinalIgnoreCase)&&!scope.IsEnterpriseAdmin)||(role.Equals("zone",StringComparison.OrdinalIgnoreCase)&&!scope.IsZoneAdmin)||(role.Equals("end-user",StringComparison.OrdinalIgnoreCase)&&!scope.IsEndUser)) throw new ForbiddenException();
        var meters=scopes.FilterMeters(db.Meters.AsNoTracking(),scope);
        var stats=new Dictionary<string,decimal>{["meters"]=await meters.CountAsync(ct),["activeMeters"]=await meters.CountAsync(m=>m.Status==MeterStatus.Active,ct),["alerts"]=await scopes.FilterAlerts(db.Alerts.AsNoTracking(),scope).CountAsync(ct),["customers"]=await scopes.FilterCustomers(db.Users.AsNoTracking(),scope).CountAsync(ct)};
        return new DashboardDto(stats,new Dictionary<string,IReadOnlyList<decimal>>());
    }

    public async Task<ConsumptionDto> ConsumptionAsync(string period,DateTime? from,DateTime? to,Guid? meterId,CancellationToken ct)
    {
        var scope=await scopes.GetScopeAsync(ct); var start=from??DateTime.UtcNow.AddMonths(-1); var end=to??DateTime.UtcNow;
        if(end<start) throw new ValidationException("Date range is invalid.");
        var readings=scopes.FilterMeterReadings(db.MeterReadings.AsNoTracking(),scope);
        if(meterId.HasValue) readings=readings.Where(r=>r.MeterId==meterId.Value);
        var consumption=await MeterConsumptionCalculator.GetAsync(readings,start,end,ct);
        var data=consumption.GroupBy(r=>r.TimestampUtc.Date).OrderBy(g=>g.Key)
            .Select(g=>new{Date=g.Key,Value=g.Sum(r=>r.ConsumptionKwh)}).ToArray();
        var labels=data.Select(x=>x.Date.ToString("yyyy-MM-dd")).ToArray(); var vals=data.Select(x=>x.Value).ToArray();
        return new ConsumptionDto(period,labels,vals, null);
    }

    public async Task<ZoneSummaryDto?> ZoneSummaryAsync(Guid zoneId,CancellationToken ct)
    {
        var scope=await scopes.GetScopeAsync(ct); scopes.EnsureZoneAccess(scope,zoneId);
        if(!await db.Zones.AnyAsync(z=>z.Id==zoneId,ct)) return null;
        var month=DateTime.UtcNow.AddMonths(-1);
        var consumption=await MeterConsumptionCalculator.GetAsync(
            db.MeterReadings.AsNoTracking().Where(r=>r.Meter.ZoneId==zoneId),month,DateTime.UtcNow,ct);
        return new ZoneSummaryDto(zoneId,await db.Users.CountAsync(u=>u.ZoneId==zoneId&&u.Role==UserRole.EndUser,ct),
            consumption.Sum(r=>r.ConsumptionKwh),
            await db.Alerts.CountAsync(a=>a.ZoneId==zoneId&&a.Severity==AlertSeverity.Critical,ct));
    }
}


