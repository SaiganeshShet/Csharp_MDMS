using System.ComponentModel.DataAnnotations;
using MDMS.Web.Models.Components;

namespace MDMS.Web.Models;

public sealed record EnterpriseDashboardData(int ZoneCount,int MeterCount,int CriticalAlertCount,IReadOnlyList<EnterpriseZoneConsumptionData> ConsumptionByZone,IReadOnlyList<EnterpriseAlertData> RecentCriticalAlerts);
public sealed record EnterpriseZoneConsumptionData(Guid ZoneId,string ZoneName,decimal ConsumptionKwh);
public sealed record EnterpriseZoneData(Guid Id,string Name,string Location,string Pincode,string? Description,decimal? Latitude,decimal? Longitude,Guid AdminUserId,string AdminName,string AdminEmail,int CustomerCount,int MeterCount,string Status,uint RowVersion);
public sealed record EnterpriseZoneDetailsData(EnterpriseZoneData Zone,IReadOnlyList<EnterpriseMeterData> Meters,IReadOnlyList<EnterpriseUserData> Users);
public sealed record EnterpriseMeterData(Guid Id,string MeterNumber,string OwnerName,string OwnerEmail,string ZoneName,string Status,decimal? LastReadingKwh,DateTime? LastReadingUtc);
public sealed record EnterpriseUserData(Guid Id,string FullName,string Email,string? Phone,string Role,string? ZoneName,Guid? ZoneId,string Status,DateTime CreatedUtc);
public sealed record EnterpriseAlertData(Guid Id,string ZoneName,string? MeterNumber,string Type,string Severity,string Status,DateTime CreatedUtc);
public sealed record EnterpriseAuditData(Guid Id,DateTime TimestampUtc,string User,string Action,string Resource,string Outcome,string? ResourceId);
public sealed record EnterpriseSettingsData(int DataRetentionDays,int AutoLogoutMinutes,int AuditRetentionDays,string TimeZone,string DefaultLanguage,string Currency,bool DefaultEmailNotificationsEnabled,bool DefaultSmsNotificationsEnabled,bool DefaultInAppNotificationsEnabled);
public sealed record EnterpriseReportData(string[] Labels,string[] ZoneNames,decimal[][] Values,decimal TotalKwh);
public sealed record EnterpriseUserCountsData(int Year,string[] Labels,int[] Active,int[] Deactivated);
public sealed record EnterpriseMapZoneData(Guid Id,string Name,string Location,decimal? Latitude,decimal? Longitude);
public sealed record EnterpriseMapSummaryData(Guid Id,string Name,int CustomerCount,decimal MonthlyConsumptionKwh,int CriticalAlertCount);
public sealed record EnterpriseZoneWriteData(string Name,string Location,string Pincode,string? Description,decimal? Latitude,decimal? Longitude,Guid AdminUserId,string? AdminFullName,string? AdminEmail);
public sealed record EnterpriseUserWriteData(string FullName,string Email,string? Phone,string Role,Guid? ZoneId);

public sealed class EnterpriseZoneFormModel
{
    public Guid? Id{get;set;}
    [Required,StringLength(120)] public string Name{get;set;}=string.Empty;
    [Required,StringLength(200)] public string Location{get;set;}=string.Empty;
    [Required,StringLength(20)] public string Pincode{get;set;}=string.Empty;
    [StringLength(500)] public string? Description{get;set;}
    [Range(-90,90)] public decimal? Latitude{get;set;}
    [Range(-180,180)] public decimal? Longitude{get;set;}
    public Guid AdminUserId{get;set;}
    [StringLength(160)] public string? AdminFullName{get;set;}
    [EmailAddress,StringLength(256)] public string? AdminEmail{get;set;}
    public EnterpriseZoneWriteData ToRequest()=>new(Name,Location,Pincode,Description,Latitude,Longitude,AdminUserId,AdminFullName,AdminEmail);
}
public sealed class EnterpriseUserFormModel
{
    public Guid Id{get;set;}
    [Required,StringLength(160)] public string FullName{get;set;}=string.Empty;
    [Required,EmailAddress,StringLength(256)] public string Email{get;set;}=string.Empty;
    [Phone,StringLength(32)] public string? Phone{get;set;}
    [Required] public string Role{get;set;}="EndUser";
    public Guid? ZoneId{get;set;}
}
public sealed class EnterpriseAuditPageModel
{
    public WebPagedResult<EnterpriseAuditData> Result{get;set;}=new([],1,25,0);public string? UserFilter{get;set;}public string? Status{get;set;}public DateTime? From{get;set;}public DateTime? To{get;set;}public string? Error{get;set;}
    public DataTableModel Table=>new("enterprise-audit",UserFilter??"",null,"desc",Result.Page,Result.PageSize,Result.TotalCount,[new("id","Log ID",false),new("timestamp","Timestamp",false),new("user","User",false),new("action","Action",false),new("resource","Resource",false),new("status","Status",false)],Result.Items.Select(x=>new TableRow(x.Id.ToString(),new Dictionary<string,string?>{{"id",x.Id.ToString("N")[..8]},{"timestamp",x.TimestampUtc.ToString("yyyy-MM-dd HH:mm:ss")+" UTC"},{"user",x.User},{"action",x.Action},{"resource",x.Resource},{"status",x.Outcome}})).ToArray(),"No audit events","Try changing filters.");
}
public sealed class EnterpriseMeterListModel
{
    public WebPagedResult<EnterpriseMeterData> Result{get;set;}=new([],1,25,0);public string? Search{get;set;}public string? Status{get;set;}public Guid? ZoneId{get;set;}public IReadOnlyList<EnterpriseZoneData> Zones{get;set;}=[];public EnterpriseReportData? Chart{get;set;}public string? Error{get;set;}
    public DataTableModel Table=>new("enterprise-meters",Search??"",null,"asc",Result.Page,Result.PageSize,Result.TotalCount,[new("meter","Meter ID",false),new("owner","Owner",false),new("zone","Zone",false),new("status","Status",false),new("reading","Last reading",false)],Result.Items.Select(x=>new TableRow(x.Id.ToString(),new Dictionary<string,string?>{{"meter",x.MeterNumber},{"owner",x.OwnerName+" · "+x.OwnerEmail},{"zone",x.ZoneName},{"status",x.Status},{"reading",x.LastReadingKwh?.ToString("N2")+" kWh"}})).ToArray(),"No meters found","Try changing the search or filters.");
}
public sealed class EnterpriseUserListModel
{
    public WebPagedResult<EnterpriseUserData> Result{get;set;}=new([],1,25,0);public string RoleTab{get;set;}="admins";public string? Search{get;set;}public string? Status{get;set;}public Guid? ZoneId{get;set;}public int Year{get;set;}public EnterpriseUserCountsData? Counts{get;set;}public IReadOnlyList<EnterpriseZoneData> Zones{get;set;}=[];public string? Error{get;set;}
    public DataTableModel Table=>new("enterprise-users",Search??"",null,"asc",Result.Page,Result.PageSize,Result.TotalCount,[new("id","ID",false),new("name","Name",false),new("email","Email",false),new("role","Role",false),new("zone","Zone",false),new("status","Status",false)],Result.Items.Select(x=>new TableRow(x.Id.ToString(),new Dictionary<string,string?>{{"id",x.Id.ToString("N")[..8]},{"name",x.FullName},{"email",x.Email},{"role",x.Role},{"zone",x.ZoneName??"—"},{"status",x.Status}},[new("Edit",$"/enterprise/users/{x.Id}/edit"),new(x.Status=="Active"?"Deactivate":"Activate",$"/enterprise/users/{x.Id}/status?active={x.Status!="Active"}","outline-secondary",true,$"{(x.Status=="Active"?"Deactivate":"Activate")} {x.FullName}?",false,true)])).ToArray(),"No users found","Try changing the search or filters.");
}
public sealed class EnterpriseZoneListModel
{
    public WebPagedResult<EnterpriseZoneData> Result{get;set;}=new([],1,25,0);public string? Search{get;set;}public string? Status{get;set;}public string? Error{get;set;}
    public DataTableModel Table=>new("enterprise-zones",Search??"",null,"asc",Result.Page,Result.PageSize,Result.TotalCount,[new("id","Zone ID",false),new("name","Name",false),new("admin","Assigned admin",false),new("meters","Meters",false),new("status","Status",false)],Result.Items.Select(z=>new TableRow(z.Id.ToString(),new Dictionary<string,string?>{{"id",z.Id.ToString("N")[..8]},{"name",z.Name},{"admin",z.AdminName+" · "+z.AdminEmail},{"meters",z.MeterCount.ToString("N0")},{"status",z.Status}},[new("View",$"/enterprise/zones/{z.Id}"),new("Edit",$"/enterprise/zones/{z.Id}/edit","outline-secondary"),new(z.Status=="Active"?"Deactivate":"Activate",$"/enterprise/zones/{z.Id}/status?active={z.Status!="Active"}","outline-secondary",true,z.Status=="Active"?$"Deactivate {z.Name}? {z.MeterCount} meter(s) are assigned to this zone.":$"Activate {z.Name}?",false,true)])).ToArray(),"No zones found","Try changing the search or status filter.");
}
public sealed class EnterpriseAlertsPageModel
{
    public IReadOnlyList<EnterpriseAlertData> Alerts{get;set;}=[];public IReadOnlyList<EnterpriseZoneData> Zones{get;set;}=[];public string? Severity{get;set;}public string? Status{get;set;}public Guid? ZoneId{get;set;}public string? Error{get;set;}
    public DataTableModel Table=>new("enterprise-alerts","",null,"desc",1,Math.Max(1,Alerts.Count),Alerts.Count,[new("type","Alert",false),new("zone","Zone",false),new("meter","Meter",false),new("severity","Severity",false),new("status","Status",false),new("created","Created",false)],Alerts.Select(x=>new TableRow(x.Id.ToString(),new Dictionary<string,string?>{{"type",x.Type},{"zone",x.ZoneName},{"meter",x.MeterNumber??"—"},{"severity",x.Severity},{"status",x.Status},{"created",x.CreatedUtc.ToLocalTime().ToString("dd MMM yyyy, HH:mm")}})).ToArray(),"No alerts","No alerts match the selected filters.");
}
public sealed record EnterpriseDashboardPageModel(EnterpriseDashboardData? Data,IReadOnlyList<EnterpriseMapZoneData> MapZones,string? Error);
public sealed record EnterpriseZoneDetailsPageModel(EnterpriseZoneDetailsData? Data,string Tab,string? Error);
public sealed record EnterpriseReportsPageModel(string Period,EnterpriseReportData? Report,string? Error);
public sealed class EnterpriseSettingsPageModel{public EnterpriseSettingsPageModel(){}public EnterpriseSettingsPageModel(EnterpriseSettingsData settings,string? error){Settings=settings;Error=error;}public EnterpriseSettingsData Settings{get;set;}=new(365,30,730,"Asia/Kolkata","en-IN","INR",true,false,true);public string? Error{get;set;}}
