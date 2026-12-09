using MDMS.Application.Abstractions;
using MDMS.Application.DTOs;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController,Authorize(Roles=nameof(UserRole.EndUser)),Route("api/end-user")]
public sealed class EndUserController(IEndUserService service):ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<UserDashboardDto>> Dashboard(CancellationToken ct)=>Ok(await service.DashboardAsync(ct));

    [HttpGet("bills")]
    public async Task<ActionResult<PagedResult<BillListItemDto>>> Bills([FromQuery]int page=1,[FromQuery]int pageSize=25,[FromQuery]string? status=null,CancellationToken ct=default)
        =>Ok(await service.BillsAsync(page,pageSize,status,ct));

    [HttpGet("bills/{id:guid}")]
    public async Task<ActionResult<BillDetailsDto>> Bill(Guid id,CancellationToken ct)
    {var bill=await service.BillAsync(id,ct);return bill is null?NotFound(new ProblemDetails{Status=404,Title="Bill not found"}):Ok(bill);}

    [HttpGet("meter-data")]
    public async Task<ActionResult<MeterDataDto>> MeterData([FromQuery]DateTime? from=null,[FromQuery]DateTime? to=null,[FromQuery]string period="week",CancellationToken ct=default)
    {
        var end=to.HasValue?to.Value.Date.AddDays(1).AddTicks(-1):DateTime.UtcNow;var start=from?.Date??end.Date.AddDays(-6);
        try{return Ok(await service.MeterDataAsync(start,end,period,ct));}
        catch(ArgumentException ex){return BadRequest(new ProblemDetails{Status=400,Title="Invalid meter data range",Detail=ex.Message});}
    }

    [HttpGet("alerts")]
    public async Task<ActionResult<IReadOnlyList<UserAlertDto>>> Alerts([FromQuery]string filter="all",CancellationToken ct=default)
    {if(filter is not("all" or "unread"))return BadRequest(new ProblemDetails{Status=400,Title="Invalid filter",Detail="Filter must be all or unread."});return Ok(await service.AlertsAsync(filter,ct));}

    [HttpPatch("alerts/{id:guid}/read")]
    public async Task<IActionResult> MarkAlertRead(Guid id,CancellationToken ct)
        =>await service.MarkAlertReadAsync(id,ct)?NoContent():NotFound(new ProblemDetails{Status=404,Title="Alert not found"});

    [HttpPost("alerts/read-all")]
    public async Task<IActionResult> MarkAllAlertsRead(CancellationToken ct){await service.MarkAllAlertsReadAsync(ct);return NoContent();}
}

[ApiController,Authorize,Route("api/consumption")]
public sealed class ConsumptionController(IEndUserService service):ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ConsumptionSeriesDto>> Get([FromQuery]string period="month",[FromQuery]DateTime? from=null,[FromQuery]DateTime? to=null,CancellationToken ct=default)
    {try{return Ok(await service.ConsumptionAsync(period,from,to,ct));}catch(ArgumentException ex){return BadRequest(new ProblemDetails{Status=400,Title="Invalid consumption query",Detail=ex.Message});}}
}

[ApiController,Authorize,Route("api/users/me")]
public sealed class ProfileController(IEndUserService service):ControllerBase
{
    [HttpGet("profile")] public async Task<ActionResult<UserProfileDto>> GetProfile(CancellationToken ct)=>Ok(await service.ProfileAsync(ct));
    [HttpPut("profile")] public async Task<ActionResult<UserProfileDto>> UpdateProfile(ProfileUpdateRequest request,CancellationToken ct)
    {
        try{return Ok(await service.UpdateProfileAsync(request,ct));}
        catch(InvalidOperationException ex){return Conflict(new ProblemDetails{Status=409,Title="Profile update conflict",Detail=ex.Message});}
        catch(ArgumentException ex){return BadRequest(new ProblemDetails{Status=400,Title="Profile update failed",Detail=ex.Message});}
    }
    [HttpGet("notification-preferences")] public async Task<ActionResult<NotificationPreferencesDto>> GetPreferences(CancellationToken ct)=>Ok(await service.NotificationPreferencesAsync(ct));
    [HttpPut("notification-preferences")] public async Task<ActionResult<NotificationPreferencesDto>> UpdatePreferences(NotificationPreferencesUpdateRequest request,CancellationToken ct)=>Ok(await service.UpdateNotificationPreferencesAsync(request,ct));
}
