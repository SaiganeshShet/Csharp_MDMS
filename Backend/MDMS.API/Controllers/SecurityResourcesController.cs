using System.Security.Claims;
using MDMS.Application.Abstractions;
using MDMS.Application.DTOs;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController,Route("api")]
public sealed class SecurityResourcesController(ISecurityResourceService resources):ControllerBase
{
    private Guid ActorId=>Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub"),out var id)?id:Guid.Empty;
    private bool Enterprise=>User.IsInRole(nameof(UserRole.EnterpriseAdmin));
    [Authorize(Roles="ZoneAdmin,EnterpriseAdmin"),HttpGet("zones/{id:guid}")]
    public async Task<ActionResult<ZoneDto>> GetZone(Guid id,CancellationToken ct){var z=await resources.ZoneAsync(ActorId,Enterprise,id,ct);return z is null?NotFound():Ok(z);}
    [Authorize(Roles="EnterpriseAdmin"),HttpGet("enterprise/zones/{id:guid}")]
    public async Task<ActionResult<ZoneDto>> GetEnterpriseZone(Guid id,CancellationToken ct){var z=await resources.ZoneAsync(ActorId,true,id,ct);return z is null?NotFound():Ok(z);}
    [Authorize(Roles="ZoneAdmin,EnterpriseAdmin"),HttpPut("zones/{id:guid}")]
    public async Task<ActionResult<ZoneDto>> UpdateZone(Guid id,ZoneWriteRequest request,CancellationToken ct){try{var z=await resources.UpdateZoneAsync(ActorId,Enterprise,id,request,ct);return z is null?NotFound():Ok(z);}catch(ArgumentException e){return BadRequest(new ProblemDetails{Status=400,Title="Invalid zone",Detail=e.Message});}}
    [Authorize(Roles="ZoneAdmin,EnterpriseAdmin"),HttpGet("meters/{id:guid}")]
    public async Task<ActionResult<MeterDto>> GetMeter(Guid id,CancellationToken ct){var m=await resources.MeterAsync(ActorId,Enterprise,id,ct);return m is null?NotFound():Ok(m);}
    [Authorize(Roles="ZoneAdmin,EnterpriseAdmin"),HttpPost("meters")]
    public async Task<ActionResult<MeterDto>> CreateMeter(MeterWriteRequest request,CancellationToken ct){try{var m=await resources.CreateMeterAsync(ActorId,Enterprise,request,ct);return m is null?Forbid():CreatedAtAction(nameof(GetMeter),new{id=m.Id},m);}catch(InvalidOperationException e){return Conflict(new ProblemDetails{Status=409,Title="Meter conflict",Detail=e.Message});}catch(ArgumentException e){return BadRequest(new ProblemDetails{Status=400,Title="Invalid meter",Detail=e.Message});}}
    [Authorize(Roles="ZoneAdmin,EnterpriseAdmin"),HttpPut("meters/{id:guid}")]
    public async Task<ActionResult<MeterDto>> UpdateMeter(Guid id,MeterWriteRequest request,CancellationToken ct){try{var m=await resources.UpdateMeterAsync(ActorId,Enterprise,id,request,ct);return m is null?NotFound():Ok(m);}catch(InvalidOperationException e){return Conflict(new ProblemDetails{Status=409,Title="Meter conflict",Detail=e.Message});}catch(ArgumentException e){return BadRequest(new ProblemDetails{Status=400,Title="Invalid meter",Detail=e.Message});}}
    [Authorize(Roles="ZoneAdmin,EnterpriseAdmin"),HttpGet("customers/{id:guid}")]
    public async Task<ActionResult<CustomerDto>> GetCustomer(Guid id,CancellationToken ct){var c=await resources.CustomerAsync(ActorId,Enterprise,id,ct);return c is null?NotFound():Ok(c);}
    [Authorize(Roles="ZoneAdmin"),HttpPost("customers")]
    public async Task<ActionResult<CustomerDto>> CreateCustomer(CustomerWriteRequest request,CancellationToken ct){try{var c=await resources.CreateCustomerAsync(ActorId,request,ct);return CreatedAtAction(nameof(GetCustomer),new{id=c.Id},c);}catch(InvalidOperationException e){return Conflict(new ProblemDetails{Status=409,Title="Customer conflict",Detail=e.Message});}catch(ArgumentException e){return BadRequest(new ProblemDetails{Status=400,Title="Invalid customer",Detail=e.Message});}}
    [Authorize(Roles="ZoneAdmin,EnterpriseAdmin"),HttpPut("customers/{id:guid}")]
    public async Task<ActionResult<CustomerDto>> UpdateCustomer(Guid id,CustomerWriteRequest request,CancellationToken ct){try{var c=await resources.UpdateCustomerAsync(ActorId,Enterprise,id,request,ct);return c is null?NotFound():Ok(c);}catch(InvalidOperationException e){return Conflict(new ProblemDetails{Status=409,Title="Customer conflict",Detail=e.Message});}}
    [Authorize(Roles="EndUser"),HttpGet("bills/{id:guid}")]
    public async Task<ActionResult<BillDto>> GetBill(Guid id,CancellationToken ct){var bill=await resources.BillAsync(ActorId,id,ct);return bill is null?NotFound():Ok(bill);}
    [Authorize(Roles="EndUser"),HttpGet("end-user/meters/{id:guid}")]
    public async Task<ActionResult<MeterDto>> GetOwnedMeter(Guid id,CancellationToken ct){var m=await resources.OwnedMeterAsync(ActorId,id,ct);return m is null?NotFound():Ok(m);}
}
