using MDMS.Web.Models;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

[Authorize(Roles="EndUser"),Route("user")]
public sealed class UserPagesController(ConsumptionApiClient consumption,BillsApiClient bills,AlertsApiClient alerts):Controller
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var response=await consumption.GetDashboardAsync(ct);
        var model=new UserDashboardPageModel{Data=response.Value,Error=response.Problem?.Detail};
        var zone=TimeZoneInfo.FindSystemTimeZoneById(response.Value?.TimeZoneId??"Asia/Kolkata");
        model.Today=TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow,zone).ToString("dddd, dd MMMM yyyy");
        model.LastSyncedLocal=response.Value?.LastSyncedUtc is { } sync
            ?$"{TimeZoneInfo.ConvertTime(new DateTimeOffset(DateTime.SpecifyKind(sync,DateTimeKind.Utc)),zone):dd MMM yyyy, hh:mm tt} ({zone.StandardName})"
            :null;
        return View(model);
    }

    [HttpGet("bills")]
    public async Task<IActionResult> Bills([FromQuery]int page=1,[FromQuery]int pageSize=10,[FromQuery]string? status=null,CancellationToken ct=default)
    {
        page=Math.Max(1,page);pageSize=Math.Clamp(pageSize,1,100);
        var response=await bills.ListAsync(page,pageSize,status,ct);
        return View(new BillsPageViewModel{Result=response.Value??new([],page,pageSize,0),Status=status,Error=response.Problem?.Detail});
    }

    [HttpGet("bills/{id:guid}")]
    public async Task<IActionResult> Bill(Guid id,CancellationToken ct)
    {
        var response=await bills.GetBillAsync(id,ct);
        if(response.StatusCode==System.Net.HttpStatusCode.NotFound)return NotFound();
        return View(new BillDetailsPageModel{Bill=response.Value,Error=response.Problem?.Detail});
    }

    [HttpGet("bills/{id:guid}/download")]
    public async Task<IActionResult> DownloadBill(Guid id,CancellationToken ct)
    {
        var response=await bills.DownloadPdfAsync(id,ct);
        return response.Succeeded&&response.Value is not null?File(response.Value,"application/pdf",$"bill-{id}.pdf"):NotFound();
    }

    [HttpGet("meter-data")]
    public async Task<IActionResult> MeterData([FromQuery]DateTime? from=null,[FromQuery]DateTime? to=null,[FromQuery]string period="week",CancellationToken ct=default)
    {
        var localToday=DateTime.Today;var start=from?.Date??localToday.AddDays(-6);var end=to?.Date??localToday;
        var response=await consumption.GetMeterDataAsync(start,end,period,ct);
        return View(new MeterDataPageModel{Data=response.Value,From=start,To=end,Period=period,Error=response.Problem?.Detail});
    }

    [HttpGet("alerts")]
    public async Task<IActionResult> Alerts([FromQuery]string filter="all",CancellationToken ct=default)
    {
        if(filter is not("all" or "unread"))filter="all";
        var response=await alerts.ListAsync(filter,ct);
        return View(new AlertsPageViewModel{Alerts=response.Value??[],Filter=filter,Error=response.Problem?.Detail});
    }

    [HttpPost("alerts/{id:guid}/read"),ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAlertRead(Guid id,[FromForm]string filter="all",CancellationToken ct=default)
    {await alerts.MarkReadAsync(id,ct);return RedirectToAction(nameof(Alerts),new{filter});}

    [HttpPost("alerts/read-all"),ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAlertsRead([FromForm]string filter="all",CancellationToken ct=default)
    {await alerts.MarkAllReadAsync(ct);return RedirectToAction(nameof(Alerts),new{filter});}
}

