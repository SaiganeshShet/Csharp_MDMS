using System.ComponentModel.DataAnnotations;
using MDMS.Web.Models.Components;

namespace MDMS.Web.Models;

public sealed record ZoneDashboardData(int ActiveMeters,decimal AverageThisMonth,decimal AveragePreviousMonth,int PendingAlerts);
public sealed record ZoneMeterData(Guid Id,string MeterNumber,string OwnerName,string OwnerEmail,string Status,decimal? LastReadingKwh,DateTime? LastReadingUtc);
public sealed record ZoneReadingData(DateTime TimestampUtc,decimal Reading,decimal Difference,string? Notes);
public sealed record ZoneMeterDetailData(Guid Id,string MeterNumber,Guid OwnerId,string OwnerName,string OwnerEmail,string? Phone,string Address,string Status,DateTime InstalledDate,string TariffCategory,decimal? LastReadingKwh,DateTime? LastReadingUtc,IReadOnlyList<ZoneReadingData> Readings);
public sealed record ZoneCustomerData(Guid Id,string FullName,string Email,string? Phone,int MeterCount,string Status);
public sealed record ZoneCustomerDetailData(Guid Id,string FullName,string Email,string? Phone,string Status,IReadOnlyList<ZoneMeterData> Meters);
public sealed record ZoneAlertData(Guid Id,string Type,string Severity,string Status,string MeterNumber,DateTime CreatedUtc);
public sealed record ZoneSettingsData(decimal HighConsumptionThresholdKwh,decimal LowConsumptionThresholdKwh,int AbnormalReadingFrequencyPerDay,int InactiveMeterDays,bool EmailNotificationsEnabled,bool SmsNotificationsEnabled,bool InAppNotificationsEnabled);
public sealed record ZoneReportData(string ZoneName,string? MeterNumber,string[] Labels,decimal[] Values,decimal TotalKwh,decimal AverageKwh,int MeterCount);
public sealed record ZoneMeterImportRow(string MeterNumber,Guid OwnerId,string Address,DateTime InstalledDate,string TariffCategory);
public sealed record ZoneMeterImportPageModel(IReadOnlyList<ZoneCustomerData> Customers,IReadOnlyList<string> ExistingMeterNumbers,string? Error=null);

public sealed class ZoneMeterFormModel
{
    public Guid? Id{get;set;}
    [Required,StringLength(64)] public string MeterNumber{get;set;}=string.Empty;
    [Required] public Guid OwnerId{get;set;}
    [Required,StringLength(300)] public string Address{get;set;}=string.Empty;
    [Required] public DateTime InstalledDate{get;set;}=DateTime.Today;
    [Required,StringLength(80)] public string TariffCategory{get;set;}=string.Empty;
    public IReadOnlyList<ZoneCustomerData> Customers{get;set;}=[];
}
public sealed class ZoneCustomerFormModel
{
    public Guid? Id{get;set;}
    [Required,StringLength(160)] public string FullName{get;set;}=string.Empty;
    [Required,EmailAddress,StringLength(256)] public string Email{get;set;}=string.Empty;
    [Phone,StringLength(32)] public string? Phone{get;set;}
}
public sealed class ZoneMeterListModel
{
    public WebPagedResult<ZoneMeterData> Result{get;set;}=new([],1,10,0);public string? Search{get;set;}public string? Status{get;set;}public string? Sort{get;set;}public string SortDir{get;set;}="asc";public string? Error{get;set;}
    public DataTableModel Table=>new("zone-meters",Search??"",Sort,SortDir,Result.Page,Result.PageSize,Result.TotalCount,[new("meterNumber","Meter ID"),new("owner","Owner"),new("status","Status"),new("lastReading","Last reading")],Result.Items.Select(m=>new TableRow(m.Id.ToString(),new Dictionary<string,string?>{{"meterNumber",m.MeterNumber},{"owner",$"{m.OwnerName} ({m.OwnerEmail})"},{"status",m.Status},{"lastReading",m.LastReadingKwh is null?"—":$"{m.LastReadingKwh:N2} kWh · {m.LastReadingUtc:dd MMM yyyy}"}},[new("View Details",$"/zone/meters/{m.Id}"),new("Edit",$"/zone/meters/{m.Id}/edit","outline-secondary"),new(m.Status=="Active"?"Deactivate":"Activate",$"/zone/meters/{m.Id}/status?active={m.Status!="Active"}","outline-secondary",true,$"{(m.Status=="Active"?"Deactivate":"Activate")} meter {m.MeterNumber}?",false,true)])).ToArray(),"No meters found","Try changing the search or status filter.",true,"Deactivate selected","/zone/meters/bulk-deactivate");
}
public sealed class ZoneCustomerListModel
{
    public WebPagedResult<ZoneCustomerData> Result{get;set;}=new([],1,10,0);public string? Search{get;set;}public string? Status{get;set;}public string? Error{get;set;}
    public DataTableModel Table=>new("zone-customers",Search??"",null,"asc",Result.Page,Result.PageSize,Result.TotalCount,[new("id","Customer ID",false),new("name","Name",false),new("email","Email",false),new("phone","Phone",false),new("meterCount","Meters",false),new("status","Status",false)],Result.Items.Select(c=>new TableRow(c.Id.ToString(),new Dictionary<string,string?>{{"id",c.Id.ToString("N")[..8]},{"name",c.FullName},{"email",c.Email},{"phone",c.Phone??"—"},{"meterCount",c.MeterCount.ToString()},{"status",c.Status}},[new("View",$"/zone/users/{c.Id}"),new("Edit",$"/zone/users/{c.Id}/edit","outline-secondary"),new(c.Status=="Active"?"Deactivate":"Activate",$"/zone/users/{c.Id}/status?active={c.Status!="Active"}","outline-secondary",true,$"{(c.Status=="Active"?"Deactivate":"Activate")} {c.FullName}?",false,true)])).ToArray(),"No customers found","Try changing the search or status filter.");
}
