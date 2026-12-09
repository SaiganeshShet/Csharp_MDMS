using MDMS.Application.Abstractions;
using MDMS.Application.DTOs.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Authorize]
[Route("api/reports")]
public sealed class ReportsController(IReportService reports) : ControllerBase
{
    [HttpGet("consumption")]
    public async Task<ActionResult<ConsumptionReportDto>> Consumption([FromQuery] DateTime from, [FromQuery] DateTime to, [FromQuery] Guid? meterId, CancellationToken ct)
        => Ok(await reports.ConsumptionAsync(from,to,meterId,ct));

    [HttpGet("consumption/export")]
    public async Task<IActionResult> ExportConsumption([FromQuery] DateTime from, [FromQuery] DateTime to, [FromQuery] Guid? meterId, [FromQuery] string format = "csv", CancellationToken ct = default)
    { var file=await reports.ExportConsumptionAsync(from,to,meterId,format,ct); return File(file.Content,file.ContentType,file.FileName); }

    [HttpGet("meter/{id:guid}")]
    public async Task<ActionResult<MeterReportDto>> Meter(Guid id,[FromQuery] DateTime from,[FromQuery] DateTime to,CancellationToken ct)
        => Ok(await reports.MeterAsync(id,from,to,ct));

    [HttpGet("enterprise-comparison")]
    public async Task<ActionResult<EnterpriseComparisonDto>> EnterpriseComparison([FromQuery] DateTime from,[FromQuery] DateTime to,CancellationToken ct)
        => Ok(await reports.EnterpriseComparisonAsync(from,to,ct));

    [HttpGet("audit-logs/export")]
    public async Task<IActionResult> ExportAuditLogs([FromQuery] DateTime from,[FromQuery] DateTime to,[FromQuery] Guid? userId,
        [FromQuery] string? action,[FromQuery] string? resource,[FromQuery] string? status,[FromQuery] string format = "csv",CancellationToken ct = default)
    { var file=await reports.ExportAuditLogsAsync(new AuditExportFilter(from,to,userId,action,resource,status,format),ct);return File(file.Content,file.ContentType,file.FileName); }
}

[ApiController]
[Authorize]
[Route("api/bills")]
public sealed class BillReportsController(IReportService reports) : ControllerBase
{
    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> Pdf(Guid id,CancellationToken ct)
    { var file=await reports.BillPdfAsync(id,ct);return File(file.Content,file.ContentType,file.FileName); }
}
