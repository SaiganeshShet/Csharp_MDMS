using MDMS.Application.Abstractions;
using MDMS.Application.DTOs.Reads;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class SecurityResourcesController(IReadService reads) : ControllerBase
{
    // Retained for the existing end-user meter-details URL. IReadService applies
    // the database-derived IScopeService filters before returning the record.
    [Authorize(Roles = nameof(UserRole.EndUser))]
    [HttpGet("end-user/meters/{id:guid}")]
    public async Task<ActionResult<ReadRecordDto>> GetOwnedMeter(Guid id, CancellationToken ct)
    {
        var meter = await reads.GetAsync("meters", id, ct);
        return meter is null
            ? NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Meter not found" })
            : Ok(meter);
    }
}
