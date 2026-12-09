using System.ComponentModel.DataAnnotations;
using MDMS.Web.Models.Components;

namespace MDMS.Web.Models;

public sealed record WebPagedResult<T>(IReadOnlyList<T> Items,int Page,int PageSize,int TotalCount);
public sealed record UserDashboardData(string FullName,string? ZoneName,decimal TodayConsumptionKwh,decimal? CurrentBillAmount,
    DateTime? CurrentBillDueDate,decimal OutstandingBalance,decimal? LastPaymentAmount,DateTime? LastPaymentDate,DateTime? LastSyncedUtc,string? SourceMeterNumber,string TimeZoneId);
public sealed record BillItemData(Guid Id,string Month,decimal Amount,DateTime DueDate,string Status,DateTime? PaidOn);
public sealed record BillDayData(DateTime Date,decimal Reading,decimal Consumption,decimal Cost);
public sealed record BillDetailsData(Guid Id,string Month,decimal Amount,DateTime DueDate,string Status,DateTime? PaidOn,string MeterNumber,string ZoneName,IReadOnlyList<BillDayData> BillDays);
public sealed record MeterReadingData(DateTime TimestampUtc,decimal Reading,decimal Difference,string? Notes);
public sealed record MeterDataPageData(string MeterNumber,string ZoneName,DateTime FromUtc,DateTime ToUtc,string Period,IReadOnlyList<string> Labels,IReadOnlyList<decimal> CurrentValues,IReadOnlyList<decimal> PreviousValues,IReadOnlyList<MeterReadingData> Readings);
public sealed record AlertData(Guid Id,string Type,string Message,string Severity,bool IsRead,DateTime CreatedUtc,string? RelatedResource);
public sealed record UserProfileData(Guid Id,string FullName,string Email,string? Phone);
public sealed record UserProfileUpdate(string FullName,string Email,string? Phone);
public sealed record NotificationPreferencesData(bool EmailEnabled,bool SmsEnabled);
public sealed record NotificationPreferencesUpdate(bool EmailEnabled,bool SmsEnabled);
public sealed class BillDetailsPageModel
{
    public BillDetailsData? Bill{get;set;}
    public string? Error{get;set;}
}

public sealed class BillsPageViewModel
{
    public WebPagedResult<BillItemData> Result{get;set;}=new([],1,25,0);
    public string? Status{get;set;}
    public string? Error{get;set;}
    public DataTableModel Table=>new("user-bills","",null,"desc",Result.Page,Result.PageSize,Result.TotalCount,
        [new("month","Month",false),new("amount","Amount",false),new("dueDate","Due date",false),new("status","Status",false)],
        Result.Items.Select(b=>new TableRow(b.Id.ToString(),new Dictionary<string,string?>{{"month",b.Month},{"amount",b.Amount.ToString("C",System.Globalization.CultureInfo.GetCultureInfo("en-IN"))},{"dueDate",b.DueDate.ToString("dd MMM yyyy")},{"status",b.Status}},
            [new("View","/user/bills/"+b.Id,"outline-primary"),new("Pay","#","outline-secondary",false,"Payments are not available yet.",true)])).ToArray(),
        "No bills yet","Your bills will appear here when they are available.");
}

public sealed class UserDashboardPageModel
{
    public UserDashboardData? Data{get;set;}
    public string Today{get;set;}=string.Empty;
    public string? LastSyncedLocal{get;set;}
    public string? Error{get;set;}
}

public sealed class MeterDataPageModel
{
    public MeterDataPageData? Data{get;set;}
    public DateTime From{get;set;}
    public DateTime To{get;set;}
    public string Period{get;set;}="week";
    public string? Error{get;set;}
    public DataTableModel? Table=>Data is null?null:new("meter-readings","",null,"asc",1,Math.Max(1,Data.Readings.Count),Data.Readings.Count,
        [new("date","Date / time",false),new("reading","Reading (kWh)",false),new("difference","Difference (kWh)",false),new("notes","Notes",false)],
        Data.Readings.Select((r,i)=>new TableRow(i.ToString(),new Dictionary<string,string?>{{"date",r.TimestampUtc.ToLocalTime().ToString("dd MMM yyyy, HH:mm")},{"reading",r.Reading.ToString("N2")},{"difference",r.Difference.ToString("N2")},{"notes",r.Notes??"—"}})).ToArray(),
        "No readings in this range","Choose another date range to see meter readings.");
}

public sealed class AlertsPageViewModel
{
    public IReadOnlyList<AlertData> Alerts{get;set;}=[];
    public string Filter{get;set;}="all";
    public string? Error{get;set;}
}

public sealed class ProfilePageViewModel
{
    public string Tab{get;set;}="profile";
    public UserProfileData? Profile{get;set;}
    public NotificationPreferencesData? Preferences{get;set;}
    public string? Error{get;set;}
    public string? Success{get;set;}
    public ProfileFormModel ProfileForm{get;set;}=new();
    public SecurityFormModel SecurityForm{get;set;}=new();
    public NotificationPreferencesFormModel PreferencesForm{get;set;}=new();
}

public sealed class ProfileFormModel
{
    [Required,StringLength(160)] public string FullName{get;set;}=string.Empty;
    [Required,EmailAddress,StringLength(256)] public string Email{get;set;}=string.Empty;
    [Phone,StringLength(32)] public string? Phone{get;set;}
}
public sealed class SecurityFormModel
{
    [Required,DataType(DataType.Password)] public string CurrentPassword{get;set;}=string.Empty;
    [Required,DataType(DataType.Password),RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$",ErrorMessage="Use at least 8 characters with uppercase, lowercase, a number, and a symbol.")] public string NewPassword{get;set;}=string.Empty;
    [Required,DataType(DataType.Password),Compare(nameof(NewPassword),ErrorMessage="The passwords do not match.")] public string ConfirmPassword{get;set;}=string.Empty;
}
public sealed class NotificationPreferencesFormModel
{
    public bool EmailEnabled{get;set;}
    public bool SmsEnabled{get;set;}
}
