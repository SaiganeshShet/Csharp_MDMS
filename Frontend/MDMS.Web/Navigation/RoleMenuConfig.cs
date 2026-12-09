namespace MDMS.Web.Navigation;

public sealed record MenuItem(string Label,string Href,string Icon);
public static class RoleMenuConfig
{
    private static readonly MenuItem[] EndUser=[new("Dashboard","/user/dashboard","âŒ‚"),new("Bills & Payments","/user/bills","â–¤"),new("Meter Data","/user/meter-data","â—·"),new("Alerts","/user/alerts","â™¢")];
    private static readonly MenuItem[] ZoneAdmin=[new("Dashboard","/zone/dashboard","⌂"),new("Meter Management","/zone/meters","▤"),new("User Management","/zone/users","♙"),new("Reports & Analytics","/zone/reports","▥"),new("Alerts","/zone/alerts","♢"),new("Settings","/zone/settings","⚙")];
    private static readonly MenuItem[] Enterprise=[new("Dashboard","/enterprise/dashboard","⌂"),new("Zone Management","/enterprise/zones","▦"),new("Meter Management","/enterprise/meters","▤"),new("User & Role Management","/enterprise/users","♙"),new("Reports & Analytics","/enterprise/reports","▥"),new("Alerts","/enterprise/alerts","♢"),new("Audit Logs","/enterprise/audit-logs","≡"),new("Settings","/enterprise/settings","⚙")];
    public static IReadOnlyList<MenuItem> ForRole(string? role)=>role?.ToLowerInvariant() switch
    { "enterpriseadmin"=>Enterprise,"zoneadmin"=>ZoneAdmin,_=>EndUser };
}


