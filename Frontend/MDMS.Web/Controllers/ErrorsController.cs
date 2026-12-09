using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

[AllowAnonymous]
public sealed class ErrorsController:Controller
{
    [HttpGet("/404")] public IActionResult NotFoundPage(){Response.StatusCode=404;return View("NotFound");}
    [HttpGet("/500")] public IActionResult ServerError(){Response.StatusCode=500;return View("ServerError");}
    [HttpGet("/maintenance")] public IActionResult Maintenance(){Response.StatusCode=503;return View();}
    [HttpGet("/errors/{statusCode:int}")] public IActionResult Status(int statusCode)
    {
        Response.StatusCode=statusCode;
        return statusCode switch{404=>View("NotFound"),500=>View("ServerError"),503=>View("Maintenance"),_=>View("NotFound")};
    }
}
