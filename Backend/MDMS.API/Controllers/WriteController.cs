using MDMS.Application.Abstractions;
using MDMS.Application.DTOs.Writes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class WriteController(IWriteService writes) : ControllerBase
{
    [HttpPost("zones")]
    public async Task<ActionResult<WriteResultDto>> CreateZone(ZoneWrite request,CancellationToken ct){var x=await writes.CreateZoneAsync(request,ct);return Created($"/api/zones/{x.Id}",x);}
    [HttpPut("zones/{id:guid}")]
    public Task<WriteResultDto> UpdateZone(Guid id,ZoneWrite request,CancellationToken ct)=>writes.UpdateZoneAsync(id,request,ct);
    [HttpPatch("zones/{id:guid}/status")]
    public Task<WriteResultDto> ZoneStatus(Guid id,StatusWrite request,CancellationToken ct)=>writes.SetZoneStatusAsync(id,request,ct);
    [HttpGet("zones/{id:guid}/deactivation-impact")]
    public Task<ZoneDeactivationImpactDto> ZoneDeactivationImpact(Guid id,CancellationToken ct)=>writes.GetZoneDeactivationImpactAsync(id,ct);

    [HttpPost("customers")]
    public async Task<ActionResult<WriteResultDto>> CreateCustomer(CustomerWrite request,CancellationToken ct){var x=await writes.CreateCustomerAsync(request,ct);return Created($"/api/customers/{x.Id}",x);}
    [HttpPut("customers/{id:guid}")]
    public Task<WriteResultDto> UpdateCustomer(Guid id,CustomerWrite request,CancellationToken ct)=>writes.UpdateCustomerAsync(id,request,ct);
    [HttpPatch("customers/{id:guid}/status")]
    public Task<WriteResultDto> CustomerStatus(Guid id,StatusWrite request,CancellationToken ct)=>writes.SetCustomerStatusAsync(id,request,ct);

    [HttpPost("meters")]
    public async Task<ActionResult<WriteResultDto>> CreateMeter(MeterWrite request,CancellationToken ct){var x=await writes.CreateMeterAsync(request,ct);return Created($"/api/meters/{x.Id}",x);}
    [HttpPut("meters/{id:guid}")]
    public Task<WriteResultDto> UpdateMeter(Guid id,MeterWrite request,CancellationToken ct)=>writes.UpdateMeterAsync(id,request,ct);
    [HttpPatch("meters/{id:guid}/status")]
    public Task<WriteResultDto> MeterStatus(Guid id,StatusWrite request,CancellationToken ct)=>writes.SetMeterStatusAsync(id,request,ct);

    [HttpPut("users/{id:guid}")]
    public Task<WriteResultDto> UpdateUser(Guid id,UserWrite request,CancellationToken ct)=>writes.UpdateUserAsync(id,request,ct);
    [HttpPatch("users/{id:guid}/status")]
    public Task<WriteResultDto> UserStatus(Guid id,StatusWrite request,CancellationToken ct)=>writes.SetUserStatusAsync(id,request,ct);

    [HttpPut("settings/profile")]
    public Task<WriteResultDto> Profile(ProfileWrite request,CancellationToken ct)=>writes.UpdateProfileAsync(request,ct);
    [HttpPut("settings/zone")]
    public Task<WriteResultDto> ZoneSettings(ZoneSettingsWrite request,CancellationToken ct)=>writes.UpdateZoneSettingsAsync(request,ct);
    [HttpPut("settings/enterprise")]
    public Task<WriteResultDto> EnterpriseSettings(EnterpriseSettingsWrite request,CancellationToken ct)=>writes.UpdateEnterpriseSettingsAsync(request,ct);
    [HttpPut("settings/notification-preferences")]
    public Task<WriteResultDto> NotificationPreferences(NotificationPreferencesWrite request,CancellationToken ct)=>writes.UpdateNotificationPreferencesAsync(request,ct);
    [HttpPost("auth/change-password")]
    public Task<WriteResultDto> ChangePassword(ChangePasswordWrite request,CancellationToken ct)=>writes.ChangePasswordAsync(request,ct);
    [HttpPatch("notifications/{id:guid}/read")]
    public Task<WriteResultDto> MarkRead(Guid id,NotificationReadWrite request,CancellationToken ct)=>writes.MarkNotificationReadAsync(id,request,ct);
    [HttpPost("notifications/read-all")]
    public async Task<ActionResult<object>> MarkAllRead(CancellationToken ct)=>Ok(new{updated=await writes.MarkAllNotificationsReadAsync(ct)});
}
