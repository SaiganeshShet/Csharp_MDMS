using MDMS.Application.Abstractions;
using MDMS.Domain.Enums;
using MDMS.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController,Authorize(Roles=nameof(UserRole.EndUser)),Route("api/bills")]
public sealed class BillsController(IEndUserService endUser,BillPdfRenderer pdf):ControllerBase
{
    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> DownloadPdf(Guid id,CancellationToken ct)
    {
        var bill=await endUser.BillAsync(id,ct);
        return bill is null?NotFound(new ProblemDetails{Status=404,Title="Bill not found"}):File(pdf.Render(bill),"application/pdf",$"mdms-bill-{bill.Month}.pdf");
    }
}
