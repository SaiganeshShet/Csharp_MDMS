using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

[Authorize,Route("notifications")]
public sealed class NotificationsController(NotificationsApiClient api):Controller
{
    [HttpPost("{id:guid}/read"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Read(Guid id,CancellationToken ct){_ = await api.MarkReadAsync(id,ct);return RedirectToLocalOrHome();}
    [HttpPost("read-all"),ValidateAntiForgeryToken]
    public async Task<IActionResult> ReadAll(CancellationToken ct){_ = await api.MarkAllReadAsync(ct);return RedirectToLocalOrHome();}
    private IActionResult RedirectToLocalOrHome()=>Url.IsLocalUrl(Request.Headers.Referer)?Redirect(Request.Headers.Referer!):RedirectToAction("Index","Home");
}
