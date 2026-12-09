namespace MDMS.Web.Navigation;

public sealed record MenuItem(string Label,string Href,string Icon);
public static class RoleMenuConfig
{
    private static readonly MenuItem[] EndUser=[new("Dashboard","/user/dashboard","⌂"),new("Bills & Payments","/user/bills","▤"),new("Meter Data","/user/meter-data","◷"),new("Alerts","/user/alerts","♢")];
    private static readonly MenuItem[] ZoneAdmin=[new("Dashboard","/zone/dashboard","⌂"),new("Meter Management","/Meters","▤"),new("User Management","/Customers","♙"),new("Reports & Analytics","/Reports","▥"),new("Alerts","/Alerts","♢"),new("Settings","/Settings","⚙")];
    private static readonly MenuItem[] Enterprise=[new("Dashboard","/enterprise/dashboard","⌂"),new("Zone Management","/Zones","▦"),new("Meter Management","/Meters","▤"),new("User & Role Management","/Users","♙"),new("Reports & Analytics","/Reports","▥"),new("Alerts","/Alerts","♢"),new("Audit Logs","/AuditLogs","≡"),new("Settings","/Settings","⚙")];
    public static IReadOnlyList<MenuItem> ForRole(string? role)=>role?.ToLowerInvariant() switch
    { "enterpriseadmin"=>Enterprise,"zoneadmin"=>ZoneAdmin,_=>EndUser };
}
