using System.ComponentModel.DataAnnotations;

namespace MDMS.Web.Models.Components;

public sealed record StatCardModel(string Label,string Value,string? Change=null,string? Icon=null,string Tone="blue");
public sealed record PageHeaderModel(string Title,string? Description=null,string? Eyebrow=null,string? ActionLabel=null,string? ActionUrl=null,IReadOnlyList<BreadcrumbItem>? Breadcrumbs=null);
public sealed record BreadcrumbItem(string Label,string? Href=null,bool Active=false);
public sealed record TableColumn(string Key,string Label,bool Sortable=true);
public sealed record TableAction(string Label,string Url,string Style="outline-primary",bool Confirm=false,string? ConfirmMessage=null,bool Disabled=false,bool Post=false);
public sealed record TableRow(string Id,IReadOnlyDictionary<string,string?> Cells,IReadOnlyList<TableAction>? Actions=null);
public sealed record DataTableModel(string Id,string Search,string? Sort,string SortDir,int Page,int PageSize,int TotalCount,
    IReadOnlyList<TableColumn> Columns,IReadOnlyList<TableRow> Rows,string? EmptyTitle=null,string? EmptyMessage=null,
    bool Selectable=false,string? BulkActionLabel=null,string? BulkActionUrl=null);
public sealed record StatusBadgeModel(string Status);
public sealed record ChartCardModel(string Title,string Endpoint,string Period="month",string Unit="kWh",
    IReadOnlyList<string>? Labels=null,IReadOnlyList<decimal>? Values=null,string? Description=null,
    IReadOnlyList<decimal>? PreviousValues=null,string PreviousLabel="Previous period",bool IncludeYear=true,bool IncludeDay=true);
public sealed record ModalModel(string Id,string Title,string Body,string ConfirmLabel="Save",string CancelLabel="Cancel",string? FormId=null);
public sealed record ConfirmDialogModel(string Id="confirmDialog",string Title="Please confirm",string Message="Are you sure?",string ConfirmLabel="Continue");
public sealed record InputFieldModel(string Name,string Label,string? Value=null,string Type="text",string? Placeholder=null,string? Help=null,bool Required=false,string? AutoComplete=null);
public sealed record SelectOption(string Value,string Label);
public sealed record SelectFieldModel(string Name,string Label,string? Value,IReadOnlyList<SelectOption> Options,string? Help=null,bool Required=false);
public sealed record ToggleFieldModel(string Name,string Label,bool Checked=false,string? Help=null);
public sealed record PasswordFieldModel(string Name,string Label="Password",string? Help=null,bool Required=true);
public sealed record TabItem(string Label,string Href,bool Active=false,int? Count=null);
public sealed record TabsModel(IReadOnlyList<TabItem> Items,string AriaLabel="Section tabs");
public sealed record PaginationModel(int Page,int PageSize,int TotalCount,string QueryKey="page");
public sealed record EmptyStateModel(string Title,string Message,string? ActionLabel=null,string? ActionUrl=null,string Icon="◇");
public sealed record ErrorStateModel(string Title="Something went wrong",string Message="Please try again.",string? RetryUrl=null);
public sealed record SkeletonModel(int Rows=3,string Height="1rem");
public sealed record ToastModel(string Message,string Variant="success",string Title="Notification",bool AutoHide=true);

public sealed class TableQueryModel
{
    [StringLength(120)] public string? Search { get; set; }
    [Range(1,int.MaxValue)] public int Page { get; set; }=1;
    [Range(1,200)] public int PageSize { get; set; }=25;
    public string? Sort { get; set; }
    [RegularExpression("(?i)asc|desc")] public string SortDir { get; set; }="asc";
}
