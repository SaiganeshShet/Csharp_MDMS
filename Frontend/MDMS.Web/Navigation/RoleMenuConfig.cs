namespace MDMS.Web.Navigation;

public sealed record MenuItem(string Label,string Href,string Icon);
public static class RoleMenuConfig
{
    private static readonly MenuItem[] EndUser=[new("Dashboard","/Home/Index","⌂"),new("Bills & Payments","/Bills","▤"),new("Meter Data","/MeterData","◷"),new("Alerts","/Alerts","♢")];
    private static readonly MenuItem[] ZoneAdmin=[new("Dashboard","/Home/Index","⌂"),new("Meter Management","/Meters","▤"),new("User Management","/Customers","♙"),new("Reports & Analytics","/Reports","▥"),new("Alerts","/Alerts","♢"),new("Settings","/Settings","⚙")];
    private static readonly MenuItem[] Enterprise=[new("Dashboard","/Home/Index","⌂"),new("Zone Management","/Zones","▦"),new("Meter Management","/Meters","▤"),new("User & Role Management","/Users","♙"),new("Reports & Analytics","/Reports","▥"),new("Alerts","/Alerts","♢"),new("Audit Logs","/AuditLogs","≡"),new("Settings","/Settings","⚙")];
    public static IReadOnlyList<MenuItem> ForRole(string? role)=>role?.ToLowerInvariant() switch
    { "enterpriseadmin"=>Enterprise,"zoneadmin"=>ZoneAdmin,_=>EndUser };
}
