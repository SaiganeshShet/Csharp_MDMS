using MDMS.Application.Abstractions;
using MDMS.Application.DTOs.Imports;
using MDMS.Application.DTOs.Reads;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class ImportsExportsController(IImportExportService service):ControllerBase
{
    [HttpGet("exports/meters")]
    public async Task<IActionResult> ExportMeters([FromQuery] ReadQuery filters,CancellationToken ct)
    {
        var file=await service.ExportMetersAsync(filters,ct);
        return File(file.Content,file.ContentType,file.FileName);
    }

    [HttpGet("exports/customers")]
    public async Task<IActionResult> ExportCustomers([FromQuery] ReadQuery filters,CancellationToken ct)
    {
        var file=await service.ExportCustomersAsync(filters,ct);
        return File(file.Content,file.ContentType,file.FileName);
    }

    [HttpPost("imports/customers/preview")]
    [HttpPost("imports/customers")]
    [RequestSizeLimit(10*1024*1024)]
    public Task<ImportPreviewDto> PreviewCustomers([FromForm] IFormFile file,CancellationToken ct) =>
        service.PreviewCustomersAsync(file.OpenReadStream(),file.FileName,ct);

    [HttpPost("imports/meters/preview")]
    [HttpPost("imports/meters")]
    [RequestSizeLimit(10*1024*1024)]
    public Task<ImportPreviewDto> PreviewMeters([FromForm] IFormFile file,CancellationToken ct) =>
        service.PreviewMetersAsync(file.OpenReadStream(),file.FileName,ct);

    [HttpPost("imports/{jobId:guid}/confirm")]
    public Task<ImportConfirmDto> Confirm(Guid jobId,CancellationToken ct)=>service.ConfirmAsync(jobId,ct);

    [HttpGet("imports/{jobId:guid}/errors.csv")]
    public async Task<IActionResult> ErrorReport(Guid jobId,CancellationToken ct)
    {
        var file=await service.ExportErrorsAsync(jobId,ct);
        return File(file.Content,file.ContentType,file.FileName);
    }

    [HttpPost("meters/bulk-deactivate")]
    public Task<BulkActionResultDto> BulkDeactivateMeters(BulkActionRequest request,CancellationToken ct) =>
        service.BulkDeactivateMetersAsync(request,ct);

    [HttpPost("customers/bulk-deactivate")]
    public Task<BulkActionResultDto> BulkDeactivateCustomers(BulkActionRequest request,CancellationToken ct) =>
        service.BulkDeactivateCustomersAsync(request,ct);
}
