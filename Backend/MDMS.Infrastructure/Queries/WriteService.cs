using FluentValidation;
using MDMS.Application.Abstractions;
using MDMS.Application.DTOs.Writes;
using MDMS.Application.Exceptions;
using MDMS.Application.Security;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ValidationException = MDMS.Application.Exceptions.ValidationException;

namespace MDMS.Infrastructure.Queries;

public sealed class WriteService(MdmsDbContext db,IScopeService scopes,UserManager<ApplicationUser> users,
    IAccountSetupNotifier notifier,IEnumerable<IValidator<ZoneWrite>> zoneValidators,
    IEnumerable<IValidator<CustomerWrite>> customerValidators,IEnumerable<IValidator<MeterWrite>> meterValidators,
    IEnumerable<IValidator<UserWrite>> userValidators,IEnumerable<IValidator<ZoneSettingsWrite>> zoneSettingValidators,
    IEnumerable<IValidator<EnterpriseSettingsWrite>> enterpriseValidators,IEnumerable<IValidator<ProfileWrite>> profileValidators,
    IEnumerable<IValidator<ChangePasswordWrite>> passwordValidators) : IWriteService
{
    private async Task Validate<T>(T request,IEnumerable<IValidator<T>> validators,CancellationToken ct){foreach(var v in validators)await v.ValidateAndThrowAsync(request,ct);}
    private static void Conflict(string message)=>throw new ConflictException(message);
    private static void Require(bool condition,string message){if(!condition)throw new ForbiddenException(message);}
    private Task Audit(ScopeContext s,string action,string resource,Guid id,string? detail=null){db.AuditLogs.Add(new AuditLog{Id=Guid.NewGuid(),ActorUserId=s.UserId,Action=action,Resource=resource,ResourceId=id.ToString(),Outcome="Success",Metadata=detail,TimestampUtc=DateTime.UtcNow});return Task.CompletedTask;}
    private async Task Save(CancellationToken ct){try{await db.SaveChangesAsync(ct);}catch(DbUpdateConcurrencyException){Conflict("The record changed since it was loaded. Reload and retry.");}catch(DbUpdateException e) when(e.InnerException?.Message.Contains("unique",StringComparison.OrdinalIgnoreCase)==true||e.InnerException?.Message.Contains("duplicate",StringComparison.OrdinalIgnoreCase)==true){Conflict("A record with the same unique value already exists.");}}
    private async Task<ApplicationUser> CreateUser(string name,string email,string? phone,UserRole role,Guid? zone,CancellationToken ct)
    {
        var user=new ApplicationUser{Id=Guid.NewGuid(),UserName=email,Email=email,FullName=name,Phone=phone,Role=role,ZoneId=zone,Status=UserStatus.Active,CreatedUtc=DateTime.UtcNow,EmailConfirmed=true};
        var result=await users.CreateAsync(user);
        if(!result.Succeeded)throw new ValidationException(string.Join("; ",result.Errors.Select(e=>e.Description)));
        var roleResult=await users.AddToRoleAsync(user,role.ToString());
        if(!roleResult.Succeeded)throw new ValidationException(string.Join("; ",roleResult.Errors.Select(e=>e.Description)));
        return user;
    }
    private async Task SetupEmail(ApplicationUser user,CancellationToken ct){var token=await users.GeneratePasswordResetTokenAsync(user);await notifier.SendAsync(user.Email!,user.FullName,token,ct);}

    public async Task<WriteResultDto> CreateZoneAsync(ZoneWrite r,CancellationToken ct){await Validate(r,zoneValidators,ct);var s=await scopes.GetScopeAsync(ct);Require(s.IsEnterpriseAdmin,"Only EnterpriseAdmin can create zones.");await using var tx=await db.Database.BeginTransactionAsync(ct);if(await db.Users.AnyAsync(u=>u.NormalizedEmail==r.AdminEmail.ToUpper(),ct))throw new ConflictException("Admin email is already in use.");var admin=await CreateUser(r.AdminName,r.AdminEmail,r.AdminPhone,UserRole.ZoneAdmin,null,ct);var zone=new Zone{Id=Guid.NewGuid(),Name=r.Name,Location=r.Location,Pincode=r.Pincode,Description=r.Description,Latitude=r.Latitude,Longitude=r.Longitude,AdminUserId=admin.Id,Status=ZoneStatus.Active};admin.ZoneId=zone.Id;db.Zones.Add(zone);await Audit(s,"Create","Zone",zone.Id);await Audit(s,"Create","User",admin.Id,"Role=ZoneAdmin");await Save(ct);await tx.CommitAsync(ct);await SetupEmail(admin,ct);return new(zone.Id,"zone",zone.Status.ToString(),0,zone.RowVersion);}
    public async Task<WriteResultDto> UpdateZoneAsync(Guid id,ZoneWrite r,CancellationToken ct)
    {
        var s=await scopes.GetScopeAsync(ct);
        var visible=await scopes.FilterZones(db.Zones.AsNoTracking(),s).AnyAsync(z=>z.Id==id,ct);
        if(!visible)throw new NotFoundException("Zone not found in your authorized scope.");
        Require(s.IsEnterpriseAdmin,"Only EnterpriseAdmin can update zones.");
        await Validate(r,zoneValidators,ct);
        var z=await db.Zones.Include(x=>x.AdminUser).SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new NotFoundException("Zone not found.");
        if(r.RowVersion is null)throw new ValidationException("RowVersion is required.");
        db.Entry(z).Property(x=>x.RowVersion).OriginalValue=r.RowVersion.Value;
        if(!string.Equals(z.AdminUser.Email,r.AdminEmail,StringComparison.OrdinalIgnoreCase)&&await users.Users.AnyAsync(x=>x.Id!=z.AdminUserId&&x.NormalizedEmail==users.NormalizeEmail(r.AdminEmail),ct))throw new ConflictException("Admin email is already in use.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        z.Name=r.Name;z.Location=r.Location;z.Pincode=r.Pincode;z.Description=r.Description;z.Latitude=r.Latitude;z.Longitude=r.Longitude;
        z.AdminUser.FullName=r.AdminName;z.AdminUser.Email=r.AdminEmail;z.AdminUser.NormalizedEmail=users.NormalizeEmail(r.AdminEmail);z.AdminUser.UserName=r.AdminEmail;z.AdminUser.NormalizedUserName=users.NormalizeName(r.AdminEmail);z.AdminUser.Phone=r.AdminPhone;
        await Audit(s,"Update","Zone",id);await Audit(s,"Update","User",z.AdminUserId,"ZoneAdminProfileChanged");await Save(ct);await tx.CommitAsync(ct);
        return new(id,"zone",z.Status.ToString(),null,z.RowVersion);
    }
    public async Task<WriteResultDto> SetZoneStatusAsync(Guid id,StatusWrite r,CancellationToken ct){var s=await scopes.GetScopeAsync(ct);Require(s.IsEnterpriseAdmin,"Only EnterpriseAdmin can change zone status.");if(!Enum.TryParse<ZoneStatus>(r.Status,true,out var status))throw new ValidationException("Invalid zone status.");var z=await db.Zones.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new NotFoundException("Zone not found.");db.Entry(z).Property(x=>x.RowVersion).OriginalValue=r.RowVersion;var affected=await db.Meters.CountAsync(m=>m.ZoneId==id,ct);z.Status=status;await Audit(s,status==ZoneStatus.Active?"Activate":"Deactivate","Zone",id,$"AffectedMeters={affected}");await Save(ct);return new(id,"zone",status.ToString(),affected,z.RowVersion);}

    public async Task<ZoneDeactivationImpactDto> GetZoneDeactivationImpactAsync(Guid id,CancellationToken ct){var s=await scopes.GetScopeAsync(ct);Require(s.IsEnterpriseAdmin,"Only EnterpriseAdmin can inspect zone deactivation impact.");if(!await db.Zones.AnyAsync(z=>z.Id==id,ct))throw new NotFoundException("Zone not found.");return new ZoneDeactivationImpactDto(id,await db.Meters.CountAsync(m=>m.ZoneId==id,ct));}
    public async Task<WriteResultDto> CreateCustomerAsync(CustomerWrite r,CancellationToken ct)
    {
        var s=await scopes.GetScopeAsync(ct);
        Require(s.IsZoneAdmin,"Only ZoneAdmin can create customers.");
        await Validate(r,customerValidators,ct);
        var zoneId=await users.Users.Where(u=>u.Id==s.UserId&&u.Status==UserStatus.Active&&u.Role==UserRole.ZoneAdmin).Select(u=>u.ZoneId).SingleOrDefaultAsync(ct);
        if(!zoneId.HasValue||!s.AllowedZoneIds.Contains(zoneId.Value))throw new ForbiddenException("ZoneAdmin has no assigned zone.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        if(await users.Users.AnyAsync(u=>u.NormalizedEmail==users.NormalizeEmail(r.Email),ct))throw new ConflictException("Email is already in use.");
        var user=await CreateUser(r.FullName,r.Email,r.Phone,UserRole.EndUser,zoneId.Value,ct);
        await Audit(s,"Create","Customer",user.Id);await Save(ct);await tx.CommitAsync(ct);await SetupEmail(user,ct);
        return new(user.Id,"customer",user.Status.ToString(),null,user.RowVersion);
    }
    public async Task<WriteResultDto> UpdateCustomerAsync(Guid id,CustomerWrite r,CancellationToken ct)
    {
        var s=await scopes.GetScopeAsync(ct);
        var u=await scopes.FilterCustomers(users.Users,s).SingleOrDefaultAsync(x=>x.Id==id&&x.Role==UserRole.EndUser,ct)
            ??throw new NotFoundException("Customer not found in your authorized scope.");
        await Validate(r,customerValidators,ct);
        if(r.RowVersion is null)throw new ValidationException("RowVersion is required.");
        db.Entry(u).Property(x=>x.RowVersion).OriginalValue=r.RowVersion.Value;
        if(!string.Equals(u.Email,r.Email,StringComparison.OrdinalIgnoreCase)&&await users.Users.AnyAsync(x=>x.Id!=id&&x.NormalizedEmail==users.NormalizeEmail(r.Email),ct))throw new ConflictException("Email is already in use.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        u.FullName=r.FullName;u.Phone=r.Phone;
        var email=await users.SetEmailAsync(u,r.Email);
        if(!email.Succeeded)throw new ConflictException("Email is already in use.");
        var username=await users.SetUserNameAsync(u,r.Email);
        if(!username.Succeeded)throw new ConflictException("Email is already in use.");
        await Audit(s,"Update","Customer",id);await Save(ct);await tx.CommitAsync(ct);
        return new(id,"customer",u.Status.ToString(),null,u.RowVersion);
    }
    public async Task<WriteResultDto> SetCustomerStatusAsync(Guid id,StatusWrite r,CancellationToken ct)=>await SetUserStatus(id,r,true,ct);
    public async Task<WriteResultDto> SetUserStatusAsync(Guid id,StatusWrite r,CancellationToken ct)=>await SetUserStatus(id,r,false,ct);

    private async Task<WriteResultDto> SetUserStatus(Guid id,StatusWrite r,bool customerOnly,CancellationToken ct){var s=await scopes.GetScopeAsync(ct);var u=await users.Users.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new NotFoundException("User not found.");if(customerOnly){scopes.EnsureCustomerAccess(s,id,u.ZoneId);if(u.Role!=UserRole.EndUser)throw new NotFoundException("Customer not found.");}else Require(s.IsEnterpriseAdmin,"Only EnterpriseAdmin can manage users.");if(!Enum.TryParse<UserStatus>(r.Status,true,out var status))throw new ValidationException("Invalid user status.");db.Entry(u).Property(x=>x.RowVersion).OriginalValue=r.RowVersion;u.Status=status;await Audit(s,status==UserStatus.Active?"Activate":"Deactivate",customerOnly?"Customer":"User",id);await Save(ct);return new(id,customerOnly?"customer":"user",status.ToString(),null,u.RowVersion);}

    private async Task ValidateMeter(MeterWrite r,Guid zoneId,Guid? existing,CancellationToken ct)
    {
        var owner=await users.Users.SingleOrDefaultAsync(u=>u.Id==r.OwnerId,ct)??throw new ValidationException("Owner not found.");
        if(owner.Role!=UserRole.EndUser||owner.Status!=UserStatus.Active||owner.ZoneId!=zoneId)throw new ValidationException("Meter owner must be an active customer in the same zone.");
        if(!await db.Zones.AnyAsync(z=>z.Id==zoneId&&z.Status==ZoneStatus.Active,ct))throw new ValidationException("Meter zone is missing or inactive.");
        if(await db.Meters.AnyAsync(m=>m.Id!=existing&&m.MeterNumber==r.MeterNumber,ct))throw new ConflictException("Meter number is already in use.");
    }
    public async Task<WriteResultDto> CreateMeterAsync(MeterWrite r,CancellationToken ct)
    {
        var s=await scopes.GetScopeAsync(ct);
        Guid zoneId;
        if(s.IsEnterpriseAdmin) zoneId=r.ZoneId;
        else
        {
            Require(s.IsZoneAdmin,"Only ZoneAdmin or EnterpriseAdmin can create meters.");
            zoneId=await users.Users.Where(u=>u.Id==s.UserId&&u.Role==UserRole.ZoneAdmin&&u.Status==UserStatus.Active).Select(u=>u.ZoneId).SingleOrDefaultAsync(ct)
                ??throw new ForbiddenException("ZoneAdmin has no assigned zone.");
            if(!s.AllowedZoneIds.Contains(zoneId))throw new ForbiddenException("ZoneAdmin has no authorized zone.");
        }
        var scopedRequest=r with { ZoneId=zoneId };
        await Validate(scopedRequest,meterValidators,ct);
        await ValidateMeter(scopedRequest,zoneId,null,ct);
        var m=new Meter{Id=Guid.NewGuid(),MeterNumber=scopedRequest.MeterNumber,OwnerId=scopedRequest.OwnerId,ZoneId=zoneId,InstalledDate=scopedRequest.InstalledDate,TariffCategory=scopedRequest.TariffCategory,Address=scopedRequest.Address,Status=MeterStatus.Active};
        db.Meters.Add(m);await Audit(s,"Create","Meter",m.Id);await Save(ct);
        return new(m.Id,"meter",m.Status.ToString(),null,m.RowVersion);
    }
    public async Task<WriteResultDto> UpdateMeterAsync(Guid id,MeterWrite r,CancellationToken ct)
    {
        var s=await scopes.GetScopeAsync(ct);
        var m=await scopes.FilterMeters(db.Meters,s).SingleOrDefaultAsync(x=>x.Id==id,ct)
            ??throw new NotFoundException("Meter not found in your authorized scope.");
        Require(s.IsEnterpriseAdmin||s.IsZoneAdmin,"Only ZoneAdmin or EnterpriseAdmin can update meters.");
        var zoneId=s.IsEnterpriseAdmin?r.ZoneId:m.ZoneId;
        if(!s.IsEnterpriseAdmin&&zoneId!=m.ZoneId)throw new ForbiddenException("ZoneAdmin cannot move a meter to another zone.");
        var scopedRequest=r with { ZoneId=zoneId };
        await Validate(scopedRequest,meterValidators,ct);
        await ValidateMeter(scopedRequest,zoneId,id,ct);
        if(r.RowVersion is null)throw new ValidationException("RowVersion is required.");
        db.Entry(m).Property(x=>x.RowVersion).OriginalValue=r.RowVersion.Value;
        m.MeterNumber=r.MeterNumber;m.OwnerId=r.OwnerId;m.ZoneId=zoneId;m.InstalledDate=r.InstalledDate;m.TariffCategory=r.TariffCategory;m.Address=r.Address;
        await Audit(s,"Update","Meter",id);await Save(ct);
        return new(id,"meter",m.Status.ToString(),null,m.RowVersion);
    }
    public async Task<WriteResultDto> SetMeterStatusAsync(Guid id,StatusWrite r,CancellationToken ct){var s=await scopes.GetScopeAsync(ct);var m=await db.Meters.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new NotFoundException("Meter not found.");if(!s.IsEnterpriseAdmin)Require(s.IsZoneAdmin&&s.AllowedZoneIds.Contains(m.ZoneId),"Meter is outside your zone.");if(!Enum.TryParse<MeterStatus>(r.Status,true,out var status))throw new ValidationException("Invalid meter status.");db.Entry(m).Property(x=>x.RowVersion).OriginalValue=r.RowVersion;m.Status=status;await Audit(s,status==MeterStatus.Active?"Activate":"Deactivate","Meter",id);await Save(ct);return new(id,"meter",status.ToString(),null,m.RowVersion);}

    public async Task<WriteResultDto> UpdateUserAsync(Guid id,UserWrite r,CancellationToken ct){await Validate(r,userValidators,ct);var s=await scopes.GetScopeAsync(ct);Require(s.IsEnterpriseAdmin,"Only EnterpriseAdmin can manage users.");var u=await users.Users.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new NotFoundException("User not found.");if(r.Role==UserRole.EnterpriseAdmin&&r.ZoneId.HasValue||r.Role!=UserRole.EnterpriseAdmin&&!r.ZoneId.HasValue)throw new ValidationException("EnterpriseAdmin users cannot have a zone; other roles require one.");if(r.ZoneId.HasValue&&!await db.Zones.AnyAsync(z=>z.Id==r.ZoneId,ct))throw new ValidationException("Zone does not exist.");db.Entry(u).Property(x=>x.RowVersion).OriginalValue=r.RowVersion;var oldRole=u.Role;var oldStatus=u.Status;u.FullName=r.FullName;u.Phone=r.Phone;u.Role=r.Role;u.ZoneId=r.ZoneId;if(r.Status.HasValue)u.Status=r.Status.Value;await using var tx=await db.Database.BeginTransactionAsync(ct);if(oldRole!=r.Role){var rem=await users.RemoveFromRoleAsync(u,oldRole.ToString());if(!rem.Succeeded)throw new ValidationException(string.Join("; ",rem.Errors.Select(e=>e.Description)));var add=await users.AddToRoleAsync(u,r.Role.ToString());if(!add.Succeeded)throw new ValidationException(string.Join("; ",add.Errors.Select(e=>e.Description)));}await Audit(s,oldStatus!=u.Status?(u.Status==UserStatus.Active?"Activate":"Deactivate"):"Update","User",id);await Save(ct);await tx.CommitAsync(ct);return new(id,"user",u.Status.ToString(),null,u.RowVersion);}
    public async Task<WriteResultDto> UpdateProfileAsync(ProfileWrite r,CancellationToken ct){await Validate(r,profileValidators,ct);var s=await scopes.GetScopeAsync(ct);var u=await users.Users.SingleAsync(x=>x.Id==s.UserId,ct);if(r.RowVersion is null)throw new ValidationException("RowVersion is required.");db.Entry(u).Property(x=>x.RowVersion).OriginalValue=r.RowVersion.Value;u.FullName=r.FullName;u.Phone=r.Phone;await Audit(s,"Update","Profile",u.Id);await Save(ct);return new(u.Id,"profile","Updated",null,u.RowVersion);}
    public async Task<WriteResultDto> ChangePasswordAsync(ChangePasswordWrite r,CancellationToken ct){await Validate(r,passwordValidators,ct);var s=await scopes.GetScopeAsync(ct);var u=await users.Users.SingleAsync(x=>x.Id==s.UserId,ct);var result=await users.ChangePasswordAsync(u,r.CurrentPassword,r.NewPassword);if(!result.Succeeded)throw new ValidationException(string.Join("; ",result.Errors.Select(e=>e.Description)));await Audit(s,"Update","Password",u.Id);await Save(ct);return new(u.Id,"password","Updated");}

    public async Task<WriteResultDto> UpdateZoneSettingsAsync(ZoneSettingsWrite r,CancellationToken ct){await Validate(r,zoneSettingValidators,ct);var s=await scopes.GetScopeAsync(ct);Require(s.IsZoneAdmin,"Only ZoneAdmin can update zone settings.");var id=await users.Users.Where(u=>u.Id==s.UserId).Select(u=>u.ZoneId).SingleAsync(ct)??throw new ForbiddenException("ZoneAdmin has no assigned zone.");if(!s.AllowedZoneIds.Contains(id))throw new ForbiddenException("Zone settings are outside your zone.");var x=await db.ZoneSettings.SingleOrDefaultAsync(a=>a.ZoneId==id,ct)??throw new NotFoundException("Zone settings not found.");if(x.UpdatedUtc!=r.UpdatedUtc)Conflict("Zone settings changed since they were loaded.");x.HighConsumptionThresholdKwh=r.HighConsumptionThresholdKwh;x.LowConsumptionThresholdKwh=r.LowConsumptionThresholdKwh;x.AbnormalReadingFrequencyPerDay=r.AbnormalReadingFrequencyPerDay;x.InactiveMeterDays=r.InactiveMeterDays;x.EmailNotificationsEnabled=r.EmailNotificationsEnabled;x.SmsNotificationsEnabled=r.SmsNotificationsEnabled;x.InAppNotificationsEnabled=r.InAppNotificationsEnabled;x.UpdatedUtc=DateTime.UtcNow;await Audit(s,"Update","ZoneSettings",x.Id);await Save(ct);return new(x.Id,"zone-settings","Updated");}
    public async Task<WriteResultDto> UpdateEnterpriseSettingsAsync(EnterpriseSettingsWrite r,CancellationToken ct){await Validate(r,enterpriseValidators,ct);var s=await scopes.GetScopeAsync(ct);Require(s.IsEnterpriseAdmin,"Only EnterpriseAdmin can update enterprise settings.");var x=await db.EnterpriseSettings.FirstOrDefaultAsync(ct)??throw new NotFoundException("Enterprise settings not found.");if(x.UpdatedUtc!=r.UpdatedUtc)Conflict("Enterprise settings changed since they were loaded.");x.DataRetentionDays=r.DataRetentionDays;x.AutoLogoutMinutes=r.AutoLogoutMinutes;x.AuditRetentionDays=r.AuditRetentionDays;x.TimeZone=r.TimeZone;x.DefaultLanguage=r.DefaultLanguage;x.Currency=r.Currency;x.DefaultEmailNotificationsEnabled=r.DefaultEmailNotificationsEnabled;x.DefaultSmsNotificationsEnabled=r.DefaultSmsNotificationsEnabled;x.DefaultInAppNotificationsEnabled=r.DefaultInAppNotificationsEnabled;x.UpdatedUtc=DateTime.UtcNow;await Audit(s,"Update","EnterpriseSettings",x.Id);await Save(ct);return new(x.Id,"enterprise-settings","Updated");}
    public async Task<WriteResultDto> UpdateNotificationPreferencesAsync(NotificationPreferencesWrite r,CancellationToken ct){var s=await scopes.GetScopeAsync(ct);var p=await db.UserNotificationPreferences.SingleOrDefaultAsync(x=>x.UserId==s.UserId,ct);var isNew=p is null;if(isNew){p=new UserNotificationPreference{Id=Guid.NewGuid(),UserId=s.UserId};db.UserNotificationPreferences.Add(p);}p!.EmailEnabled=r.EmailEnabled;p.SmsEnabled=r.SmsEnabled;if(!isNew){if(r.RowVersion is null)throw new ValidationException("RowVersion is required.");db.Entry(p!).Property(x=>x.RowVersion).OriginalValue=r.RowVersion.Value;}await Audit(s,isNew?"Create":"Update","NotificationPreferences",p!.Id);await Save(ct);return new(p!.Id,"notification-preferences","Updated",null,p.RowVersion);}
    public async Task<WriteResultDto> MarkNotificationReadAsync(Guid id,NotificationReadWrite request,CancellationToken ct){var s=await scopes.GetScopeAsync(ct);var n=await db.Notifications.SingleOrDefaultAsync(x=>x.Id==id&&x.RecipientUserId==s.UserId,ct)??throw new NotFoundException("Notification not found.");db.Entry(n).Property(x=>x.RowVersion).OriginalValue=request.RowVersion;n.IsRead=true;await Audit(s,"Update","Notification",id);await Save(ct);return new(id,"notification","Read");}
    public async Task<int> MarkAllNotificationsReadAsync(CancellationToken ct){var s=await scopes.GetScopeAsync(ct);var rows=await db.Notifications.Where(x=>x.RecipientUserId==s.UserId&&!x.IsRead).ToListAsync(ct);foreach(var n in rows){n.IsRead=true;await Audit(s,"Update","Notification",n.Id);}await Save(ct);return rows.Count;}
}










