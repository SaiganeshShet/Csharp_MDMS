using MDMS.Application.Abstractions;
using MDMS.Application.DTOs.Reads;
using MDMS.Application.Exceptions;
using MDMS.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class ReadController(IReadService reads, IScopeService scopes) : ControllerBase
{
    [HttpGet("{resource}")]
    public Task<PagedResult<ReadRecordDto>> List(string resource, [FromQuery] ReadQuery query, CancellationToken ct) =>
        reads.ListAsync(resource, query, ct);

    [HttpGet("{resource}/{id:guid}")]
    public async Task<ActionResult<ReadRecordDto>> Get(string resource, Guid id, CancellationToken ct)
    {
        if (resource.Equals("zones", StringComparison.OrdinalIgnoreCase))
        {
            var scope = await scopes.GetScopeAsync(ct);
            if (!scope.IsZoneAdmin && !scope.IsEnterpriseAdmin)
                throw new ForbiddenException("Zone details require ZoneAdmin or EnterpriseAdmin.");
        }

        var result = await reads.GetAsync(resource, id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("meters/{id:guid}/readings")]
    public Task<PagedResult<ReadRecordDto>> Readings(Guid id, [FromQuery] ReadQuery query, CancellationToken ct) =>
        reads.ListAsync($"readings:{id}", query, ct);

    [HttpGet("settings/{setting}")]
    public async Task<ActionResult<ReadRecordDto>> Setting(string setting, CancellationToken ct)
    {
        var result = await reads.GetSettingAsync(setting, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("dashboard/{role}")]
    public Task<DashboardDto> Dashboard(string role, CancellationToken ct) => reads.DashboardAsync(role, ct);

    [HttpGet("dashboard/end-user")]
    public Task<DashboardDto> EndUserDashboard(CancellationToken ct) => reads.DashboardAsync("end-user", ct);

    [HttpGet("dashboard/zone")]
    public Task<DashboardDto> ZoneDashboard(CancellationToken ct) => reads.DashboardAsync("zone", ct);

    [HttpGet("dashboard/enterprise")]
    public Task<DashboardDto> EnterpriseDashboard(CancellationToken ct) => reads.DashboardAsync("enterprise", ct);

    [HttpGet("map/zones")]
    public Task<PagedResult<ReadRecordDto>> MapZones([FromQuery] ReadQuery query, CancellationToken ct) =>
        reads.ListAsync("map/zones", query, ct);

    [HttpGet("consumption")]
    public Task<ConsumptionDto> Consumption([FromQuery] string period = "month", [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null, [FromQuery] Guid? meter = null, CancellationToken ct = default) =>
        reads.ConsumptionAsync(period, from, to, meter, ct);

    [HttpGet("map/zones/{id:guid}/summary")]
    public async Task<ActionResult<ZoneSummaryDto>> ZoneSummary(Guid id, CancellationToken ct)
    {
        var result = await reads.ZoneSummaryAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }
}
