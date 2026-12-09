using System.Globalization;
using System.Security.Claims;
using MDMS.Application.Abstractions;
using MDMS.Application.DTOs;
using MDMS.Application.Exceptions;
using MDMS.Application.Security;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Queries;

public sealed class EndUserService(MdmsDbContext db,IHttpContextAccessor accessor,UserManager<ApplicationUser> users,IScopeService scopes):IEndUserService
{
    private Guid UserId
    {
        get
        {
            var principal=accessor.HttpContext?.User;
            if(principal?.Identity?.IsAuthenticated!=true)throw new UnauthorizedAccessException("Authentication is required.");
            var raw=principal.FindFirst(ClaimTypes.NameIdentifier)?.Value??principal.FindFirst("sub")?.Value;
            return Guid.TryParse(raw,out var id)?id:throw new UnauthorizedAccessException("A valid user identity is required.");
        }
    }

    public async Task<UserDashboardDto> DashboardAsync(CancellationToken ct)
    {
        var userId=UserId;
        var user=await db.Users.AsNoTracking().Where(u=>u.Id==userId).Select(u=>new{u.FullName,Zone=u.Zone==null?null:u.Zone.Name}).SingleOrDefaultAsync(ct)
            ??throw new UnauthorizedAccessException("The account is unavailable.");
        var meters=db.Meters.AsNoTracking().Where(m=>m.OwnerId==userId);
        var meterIds=meters.Select(m=>m.Id);
        var now=DateTime.UtcNow;
        var timeZoneId=await db.EnterpriseSettings.AsNoTracking().OrderBy(x=>x.Id).Select(x=>x.TimeZone).FirstOrDefaultAsync(ct)??"Asia/Kolkata";
        var timeZone=TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var localDate=TimeZoneInfo.ConvertTimeFromUtc(now,timeZone).Date;
        var dayStartUtc=TimeZoneInfo.ConvertTimeToUtc(localDate,timeZone);
        var meterReadings=db.MeterReadings.AsNoTracking().Where(r=>meterIds.Contains(r.MeterId));
        var todayReadings=await MeterConsumptionCalculator.GetAsync(meterReadings,dayStartUtc,now,ct);
        var todayConsumption=todayReadings.Sum(r=>r.ConsumptionKwh);
        var monthKey=localDate.ToString("yyyy-MM",CultureInfo.InvariantCulture);
        var currentBill=await db.Bills.AsNoTracking().Where(b=>b.CustomerId==userId&&b.Month==monthKey).OrderByDescending(b=>b.DueDate).Select(b=>new{b.Amount,b.DueDate}).FirstOrDefaultAsync(ct);
        var outstanding=await db.Bills.AsNoTracking().Where(b=>b.CustomerId==userId&&(b.Status==BillStatus.Pending||b.Status==BillStatus.Overdue)).SumAsync(b=>(decimal?)b.Amount,ct)??0m;
        var lastPayment=await db.Bills.AsNoTracking().Where(b=>b.CustomerId==userId&&b.Status==BillStatus.Paid&&b.PaidOn.HasValue).OrderByDescending(b=>b.PaidOn).Select(b=>new{b.Amount,PaidOn=b.PaidOn!.Value}).FirstOrDefaultAsync(ct);
        var latest=await db.MeterReadings.AsNoTracking().Where(r=>meterIds.Contains(r.MeterId)&&r.Timestamp<=now).OrderByDescending(r=>r.Timestamp).Select(r=>new{r.Timestamp,r.Meter.MeterNumber}).FirstOrDefaultAsync(ct);
        return new UserDashboardDto(user.FullName,user.Zone,todayConsumption,currentBill?.Amount,currentBill?.DueDate,outstanding,lastPayment?.Amount,lastPayment?.PaidOn,latest?.Timestamp,latest?.MeterNumber,timeZoneId);
    }

    public async Task<PagedResult<BillListItemDto>> BillsAsync(int page,int pageSize,string? status,CancellationToken ct)
    {
        var userId=UserId;page=Math.Max(1,page);pageSize=Math.Clamp(pageSize,1,100);
        var query=db.Bills.AsNoTracking().Where(b=>b.CustomerId==userId);
        if(Enum.TryParse<BillStatus>(status,true,out var parsed))query=query.Where(b=>b.Status==parsed);
        var count=await query.CountAsync(ct);
        var items=await query.OrderByDescending(b=>b.Month).ThenByDescending(b=>b.DueDate).Skip((page-1)*pageSize).Take(pageSize)
            .Select(b=>new BillListItemDto(b.Id,b.Month,b.Amount,b.DueDate,b.Status.ToString(),b.PaidOn)).ToListAsync(ct);
        return new PagedResult<BillListItemDto>(items,page,pageSize,count);
    }

    public async Task<BillDetailsDto> BillAsync(Guid id,CancellationToken ct)
    {
        var scope=await scopes.GetScopeAsync(ct);
        var bill=await scopes.FilterBills(db.Bills.AsNoTracking(),scope).Include(b=>b.Meter).ThenInclude(m=>m.Zone).Include(b=>b.BillDays)
            .SingleOrDefaultAsync(b=>b.Id==id,ct)
            ??throw new NotFoundException("Bill was not found in your authorized scope.");
        return new BillDetailsDto(bill.Id,bill.Month,bill.Amount,bill.DueDate,bill.Status.ToString(),bill.PaidOn,bill.Meter.MeterNumber,bill.Meter.Zone.Name,
            bill.BillDays.OrderBy(d=>d.Date).Select(d=>new BillDayDto(d.Date,d.Reading,d.Consumption,d.Cost)).ToArray());
    }

    public async Task<MeterDataDto> MeterDataAsync(DateTime fromUtc,DateTime toUtc,string period,CancellationToken ct)
    {
        ValidatePeriod(period);NormalizeRange(ref fromUtc,ref toUtc);
        var userId=UserId;
        var meter=await db.Meters.AsNoTracking().Where(m=>m.OwnerId==userId).OrderByDescending(m=>m.LastReadingUtc).Select(m=>new{m.Id,m.MeterNumber,Zone=m.Zone.Name}).FirstOrDefaultAsync(ct);
        if(meter is null)return new MeterDataDto("","",fromUtc,toUtc,period,[],[],[],[]);
        var duration=toUtc-fromUtc;var previousFrom=fromUtc-duration-TimeSpan.FromTicks(1);var previousTo=fromUtc-TimeSpan.FromTicks(1);
        var readings=await db.MeterReadings.AsNoTracking().Where(r=>r.MeterId==meter.Id&&r.Timestamp>=fromUtc&&r.Timestamp<=toUtc).OrderBy(r=>r.Timestamp).Select(r=>new{r.Timestamp,r.ValueKwh,r.Notes}).ToListAsync(ct);
        decimal previousReading=await db.MeterReadings.AsNoTracking().Where(r=>r.MeterId==meter.Id&&r.Timestamp<fromUtc).OrderByDescending(r=>r.Timestamp).Select(r=>(decimal?)r.ValueKwh).FirstOrDefaultAsync(ct)??0m;
        var rows=readings.Select(r=>{var diff=r.ValueKwh-previousReading;previousReading=r.ValueKwh;return new MeterReadingDto(r.Timestamp,r.ValueKwh,diff,r.Notes);}).ToArray();
        var meterReadings=db.MeterReadings.AsNoTracking().Where(r=>r.MeterId==meter.Id);
        var current=await AggregateAsync(meterReadings,period,fromUtc,toUtc,ct);
        var previous=await AggregateAsync(meterReadings,period,previousFrom,previousTo,ct);
        var labels=Labels(period,fromUtc,toUtc);
        return new MeterDataDto(meter.MeterNumber,meter.Zone,fromUtc,toUtc,period,labels,current,previous,rows);
    }

    public async Task<ConsumptionSeriesDto> ConsumptionAsync(string period,DateTime? fromUtc,DateTime? toUtc,CancellationToken ct)
    {
        ValidatePeriod(period);
        var now=DateTime.UtcNow;
        var end=toUtc?.ToUniversalTime()??now;
        var start=fromUtc?.ToUniversalTime()??period.ToLowerInvariant() switch
        {"day"=>end.Date,"week"=>end.Date.AddDays(-6),"month"=>new DateTime(end.Year,end.Month,1,0,0,0,DateTimeKind.Utc),_=>new DateTime(end.Year,1,1,0,0,0,DateTimeKind.Utc)};
        NormalizeRange(ref start,ref end);
        var userId=UserId;var meterIds=db.Meters.AsNoTracking().Where(m=>m.OwnerId==userId).Select(m=>m.Id);
        var query=db.MeterReadings.AsNoTracking().Where(r=>meterIds.Contains(r.MeterId));
        var values=await AggregateAsync(query,period,start,end,ct);
        return new ConsumptionSeriesDto(period,Labels(period,start,end),values);
    }

    public async Task<IReadOnlyList<UserAlertDto>> AlertsAsync(string? filter,CancellationToken ct)
    {
        var userId=UserId;var query=db.Notifications.AsNoTracking().Where(n=>n.RecipientUserId==userId);
        if(filter?.Equals("unread",StringComparison.OrdinalIgnoreCase)==true)query=query.Where(n=>!n.IsRead);
        return await query.OrderByDescending(n=>n.CreatedUtc).Select(n=>new UserAlertDto(n.Id,n.Type,n.Message,Severity(n.Type),n.IsRead,n.CreatedUtc,n.RelatedResource)).ToListAsync(ct);
    }

    public async Task<bool> MarkAlertReadAsync(Guid id,CancellationToken ct)
    {
        var userId=UserId;var item=await db.Notifications.SingleOrDefaultAsync(n=>n.Id==id&&n.RecipientUserId==userId,ct);if(item is null)return false;
        if(!item.IsRead){item.IsRead=true;AddAudit(userId,"Notification.Read","Notification",id);await db.SaveChangesAsync(ct);}return true;
    }
    public async Task MarkAllAlertsReadAsync(CancellationToken ct)
    {
        var userId=UserId;var unread=await db.Notifications.Where(n=>n.RecipientUserId==userId&&!n.IsRead).ToListAsync(ct);
        foreach(var item in unread)item.IsRead=true;
        if(unread.Count>0){AddAudit(userId,"Notification.ReadAll","Notification",null);await db.SaveChangesAsync(ct);}
    }

    public async Task<UserProfileDto> ProfileAsync(CancellationToken ct)
    {var id=UserId;return await db.Users.AsNoTracking().Where(u=>u.Id==id).Select(u=>new UserProfileDto(u.Id,u.FullName,u.Email??"",u.Phone)).SingleAsync(ct);}

    public async Task<UserProfileDto> UpdateProfileAsync(ProfileUpdateRequest request,CancellationToken ct)
    {
        var id=UserId;var fullName=request.FullName.Trim();var email=request.Email.Trim();
        if(string.IsNullOrWhiteSpace(fullName)||string.IsNullOrWhiteSpace(email))throw new ArgumentException("Name and email are required.");
        if(await db.Users.AnyAsync(u=>u.Id!=id&&u.Email==email,ct))throw new InvalidOperationException("That email address is already in use.");
        await using var transaction=await db.Database.BeginTransactionAsync(ct);
        var user=await users.FindByIdAsync(id.ToString())??throw new UnauthorizedAccessException("The account is unavailable.");
        user.FullName=fullName;user.Phone=request.Phone?.Trim();
        var emailResult=await users.SetEmailAsync(user,email);
        if(!emailResult.Succeeded)throw new ArgumentException(string.Join(" ",emailResult.Errors.Select(e=>e.Description)));
        var nameResult=await users.SetUserNameAsync(user,email);
        if(!nameResult.Succeeded)throw new ArgumentException(string.Join(" ",nameResult.Errors.Select(e=>e.Description)));
        AddAudit(id,"Profile.Updated","User",id);await db.SaveChangesAsync(ct);await transaction.CommitAsync(ct);
        return new UserProfileDto(id,user.FullName,user.Email??email,user.Phone);
    }

    public async Task<NotificationPreferencesDto> NotificationPreferencesAsync(CancellationToken ct)
    {var id=UserId;var p=await db.UserNotificationPreferences.AsNoTracking().SingleOrDefaultAsync(x=>x.UserId==id,ct);return new NotificationPreferencesDto(p?.EmailEnabled??true,p?.SmsEnabled??false);}

    public async Task<NotificationPreferencesDto> UpdateNotificationPreferencesAsync(NotificationPreferencesUpdateRequest request,CancellationToken ct)
    {
        var id=UserId;await using var transaction=await db.Database.BeginTransactionAsync(ct);
        var preference=await db.UserNotificationPreferences.SingleOrDefaultAsync(x=>x.UserId==id,ct);
        if(preference is null){preference=new UserNotificationPreference{Id=Guid.NewGuid(),UserId=id};db.UserNotificationPreferences.Add(preference);}
        preference.EmailEnabled=request.EmailEnabled;preference.SmsEnabled=request.SmsEnabled;
        AddAudit(id,"NotificationPreferences.Updated","UserNotificationPreference",preference.Id);await db.SaveChangesAsync(ct);await transaction.CommitAsync(ct);
        return new NotificationPreferencesDto(preference.EmailEnabled,preference.SmsEnabled);
    }

    public async Task ChangePasswordAsync(string currentPassword,string newPassword,CancellationToken ct)
    {
        var id=UserId;await using var transaction=await db.Database.BeginTransactionAsync(ct);
        var user=await users.FindByIdAsync(id.ToString())??throw new UnauthorizedAccessException("The account is unavailable.");
        var result=await users.ChangePasswordAsync(user,currentPassword,newPassword);
        if(!result.Succeeded)throw new ArgumentException(result.Errors.Any(e=>e.Code=="PasswordMismatch")?"The current password is incorrect.":string.Join(" ",result.Errors.Select(e=>e.Description)));
        AddAudit(id,"Password.Changed","User",id);await db.SaveChangesAsync(ct);await transaction.CommitAsync(ct);
    }

    private void AddAudit(Guid userId,string action,string resource,Guid? id)=>db.AuditLogs.Add(new AuditLog{Id=Guid.NewGuid(),ActorUserId=userId,Action=action,Resource=resource,ResourceId=id?.ToString(),Outcome="Success",TimestampUtc=DateTime.UtcNow});
    private static string Severity(string type)=>type.Contains("critical",StringComparison.OrdinalIgnoreCase)||type.Contains("high",StringComparison.OrdinalIgnoreCase)?"Critical":type.Contains("due",StringComparison.OrdinalIgnoreCase)||type.Contains("maintenance",StringComparison.OrdinalIgnoreCase)?"Warning":"Info";

    private static void ValidatePeriod(string period){if(!new[]{"day","week","month","year"}.Contains(period,StringComparer.OrdinalIgnoreCase))throw new ArgumentException("Period must be day, week, month, or year.");}
    private static void NormalizeRange(ref DateTime from,ref DateTime to)
    {
        from=DateTime.SpecifyKind(from,DateTimeKind.Utc);to=DateTime.SpecifyKind(to,DateTimeKind.Utc);
        if(from>to||to-from>TimeSpan.FromDays(366*5))throw new ArgumentException("Provide a valid date range no longer than five years.");
    }
    private static string[] Labels(string period,DateTime from,DateTime to)=>period.ToLowerInvariant() switch
    {"day"=>Enumerable.Range(0,24).Select(h=>$"{h:00}:00").ToArray(),"week"=>Enumerable.Range(0,7).Select(i=>from.Date.AddDays(i).ToString("MMM d",CultureInfo.InvariantCulture)).ToArray(),"month"=>Enumerable.Range(1,5).Select(i=>$"Week {i}").ToArray(),_=>Enumerable.Range(1,12).Select(m=>CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(m)).ToArray()};
    private static async Task<decimal[]> AggregateAsync(IQueryable<MeterReading> query,string period,DateTime from,DateTime to,CancellationToken ct)
    {
        var readings=await MeterConsumptionCalculator.GetAsync(query,from,to,ct);
        var result=new decimal[period.ToLowerInvariant() switch{"day"=>24,"week"=>7,"month"=>5,_=>12}];
        switch(period.ToLowerInvariant())
        {
            case "day":
                foreach(var bucket in readings.GroupBy(r=>r.TimestampUtc.Hour))result[bucket.Key]=bucket.Sum(r=>r.ConsumptionKwh);
                break;
            case "week":
                foreach(var bucket in readings.GroupBy(r=>r.TimestampUtc.Date)){var index=(bucket.Key.Date-from.Date).Days;if(index>=0&&index<7)result[index]=bucket.Sum(r=>r.ConsumptionKwh);}
                break;
            case "month":
                foreach(var bucket in readings.GroupBy(r=>(r.TimestampUtc.Day-1)/7)){if(bucket.Key>=0&&bucket.Key<5)result[bucket.Key]=bucket.Sum(r=>r.ConsumptionKwh);}
                break;
            default:
                foreach(var bucket in readings.GroupBy(r=>r.TimestampUtc.Month)){if(bucket.Key>=1&&bucket.Key<=12)result[bucket.Key-1]=bucket.Sum(r=>r.ConsumptionKwh);}
                break;
        }
        return result;
    }
}
