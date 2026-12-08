using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

[Authorize]
public sealed class WorkspaceController:Controller
{
    [HttpGet("/user/dashboard"),Authorize(Roles="EndUser")] public IActionResult UserDashboard()=>Page("Dashboard","Your electricity use and account at a glance.");
    [HttpGet("/zone/dashboard"),Authorize(Roles="ZoneAdmin")] public IActionResult ZoneDashboard()=>Page("Dashboard","Zone operations and customer activity at a glance.");
    [HttpGet("/enterprise/dashboard"),Authorize(Roles="EnterpriseAdmin")] public IActionResult EnterpriseDashboard()=>Page("Dashboard","Enterprise operations at a glance.");
    [HttpGet("/Bills"),Authorize(Roles="EndUser")] public IActionResult Bills()=>Page("Bills & Payments","Review your bills and payment status.");
    [HttpGet("/MeterData"),Authorize(Roles="EndUser")] public IActionResult MeterData()=>Page("Meter Data","Review readings and consumption for your meters.");
    [HttpGet("/Zones"),Authorize(Roles="EnterpriseAdmin")] public IActionResult Zones()=>Page("Zone Management","Manage operating zones.");
    [HttpGet("/Meters"),Authorize(Roles="ZoneAdmin,EnterpriseAdmin")] public IActionResult Meters()=>Page("Meter Management","Manage meters and their customer assignments.");
    [HttpGet("/Customers"),Authorize(Roles="ZoneAdmin")] public IActionResult Customers()=>Page("User Management","Manage customers in your zone.");
    [HttpGet("/Users"),Authorize(Roles="EnterpriseAdmin")] public IActionResult Users()=>Page("User & Role Management","Manage user accounts and permitted roles.");
    [HttpGet("/Reports"),Authorize(Roles="ZoneAdmin,EnterpriseAdmin")] public IActionResult Reports()=>Page("Reports & Analytics","Explore consumption and operational reports.");
    [HttpGet("/Alerts"),Authorize] public IActionResult Alerts()=>Page("Alerts","Review current alerts.");
    [HttpGet("/AuditLogs"),Authorize(Roles="EnterpriseAdmin")] public IActionResult AuditLogs()=>Page("Audit Logs","Review administrative audit activity.");
    [HttpGet("/Settings"),Authorize] public IActionResult Settings()=>Page("Settings","Manage your permitted settings.");
    [HttpGet("/Profile"),Authorize] public IActionResult Profile()=>Page("Profile","Manage your profile.");
    private IActionResult Page(string title,string description){ViewData["Title"]=title;ViewData["Description"]=description;return View("Workspace");}
}
