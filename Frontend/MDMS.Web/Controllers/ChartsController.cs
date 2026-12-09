using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace MDMS.Web.Controllers;

[ApiController,Authorize,Route("chart-data")]
public sealed class ChartsController(ConsumptionApiClient consumption,ReportsApiClient reports):ControllerBase
{
    [HttpGet("consumption")]
    public async Task<IActionResult> Consumption([FromQuery]string period="month",[FromQuery]DateTime? from=null,[FromQuery]DateTime? to=null,CancellationToken ct=default)
    {
        if(!new[]{"day","week","month","year"}.Contains(period,StringComparer.OrdinalIgnoreCase))
            return BadRequest(new ProblemDetails{Status=400,Title="Invalid period",Detail="Period must be day, week, month, or year."});
        if(from.HasValue&&to.HasValue&&from>to)return BadRequest(new ProblemDetails{Status=400,Title="Invalid date range",Detail="The start date must be before the end date."});
        var result=await consumption.GetSeriesAsync(period,from,to,ct);
        if(result.Succeeded)return new JsonResult(result.Value);
        return StatusCode((int)result.StatusCode,new ProblemDetails{Status=(int)result.StatusCode,Title=result.Problem?.Title??"Consumption request failed",Detail=result.Problem?.Detail});
    }

    [HttpGet("meter-data")]
    public async Task<IActionResult> MeterData([FromQuery]DateTime from,[FromQuery]DateTime to,[FromQuery]string period="week",CancellationToken ct=default)
    {
        if(from>to||!new[]{"day","week","month"}.Contains(period,StringComparer.OrdinalIgnoreCase))return BadRequest(new ProblemDetails{Status=400,Title="Invalid meter data range",Detail="Choose a valid date range and Day, Week, or Month period."});
        var result=await consumption.GetMeterDataSeriesAsync(from,to,period,ct);
        if(result.Succeeded)return new JsonResult(result.Value);
        return StatusCode((int)result.StatusCode,new ProblemDetails{Status=(int)result.StatusCode,Title=result.Problem?.Title??"Meter data request failed",Detail=result.Problem?.Detail});
    }

    [HttpGet("zone-consumption")]
    [Authorize(Roles="ZoneAdmin")]
    public async Task<IActionResult> ZoneConsumption([FromQuery]DateTime? from=null,[FromQuery]DateTime? to=null,[FromQuery]Guid? meterId=null,[FromQuery]string period="week",CancellationToken ct=default)
    {
        var end=to??DateTime.Today;var start=from??(period.Equals("month",StringComparison.OrdinalIgnoreCase)?new DateTime(end.Year,end.Month,1):end.AddDays(-6));
        if(start>end)return BadRequest(new ProblemDetails{Status=400,Title="Invalid date range"});
        var result=await reports.GetZoneReportAsync(start,end,meterId,ct);
        if(result.Succeeded)return new JsonResult(new{labels=result.Value!.Labels,values=result.Value.Values});
        return StatusCode((int)result.StatusCode,new ProblemDetails{Status=(int)result.StatusCode,Title=result.Problem?.Title??"Zone consumption request failed",Detail=result.Problem?.Detail});
    }
}
