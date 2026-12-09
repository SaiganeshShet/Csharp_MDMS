using System.Globalization;
using System.Text;
using MDMS.Application.Abstractions;
using MDMS.Application.DTOs.Reports;
using MDMS.Application.Exceptions;
using MDMS.Application.Security;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MDMS.Infrastructure.Queries;

public sealed class ReportService(MdmsDbContext db, IScopeService scopes) : IReportService
{
    static ReportService() => QuestPDF.Settings.License = LicenseType.Community;

    public async Task<ConsumptionReportDto> ConsumptionAsync(DateTime fromUtc, DateTime toUtc, Guid? meterId, CancellationToken ct)
    {
        ValidateRange(fromUtc,toUtc);
        var scope=await scopes.GetScopeAsync(ct);
        var meters=scopes.FilterMeters(db.Meters.AsNoTracking(),scope);
        if(meterId.HasValue) meters=meters.Where(m=>m.Id==meterId.Value);
        var ids=meters.Select(m=>m.Id);
        if(meterId.HasValue && !await ids.AnyAsync(ct)) throw new NotFoundException("Meter was not found in your authorized scope.");
        var query=db.MeterReadings.AsNoTracking().Where(r=>ids.Contains(r.MeterId)&&r.Timestamp>=fromUtc&&r.Timestamp<=toUtc);
        var grouped=await query.GroupBy(r=>r.Timestamp.Date).Select(g=>new {Date=g.Key,Total=g.Sum(x=>x.ValueKwh),Count=g.Count()}).OrderBy(g=>g.Date).ToListAsync(ct);
        var context= meterId.HasValue ? await meters.Select(m=>new {m.MeterNumber,Zone=m.Zone.Name}).SingleAsync(ct) : null;
        return new ConsumptionReportDto(fromUtc,toUtc,grouped.Sum(x=>x.Total),grouped.Sum(x=>x.Count),context?.Zone,context?.MeterNumber,
            grouped.Select(x=>new ConsumptionPointDto(DateTime.SpecifyKind(x.Date,DateTimeKind.Utc),x.Total)).ToArray());
    }

    public async Task<ReportFileDto> ExportConsumptionAsync(DateTime fromUtc,DateTime toUtc,Guid? meterId,string format,CancellationToken ct)
    {
        var report=await ConsumptionAsync(fromUtc,toUtc,meterId,ct);
        return File(format,"consumption-report",report.Trend.Select(x=>new[]{x.PeriodUtc.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),x.Consumption.ToString(CultureInfo.InvariantCulture)}).Prepend(new[]{"Date (UTC)","Consumption (kWh)"}).ToArray(),
            "Consumption Report",$"Zone: {report.ZoneContext??"Authorized zones"}; Meter: {report.MeterContext??"All meters"}",fromUtc,toUtc);
    }

    public async Task<MeterReportDto> MeterAsync(Guid meterId,DateTime fromUtc,DateTime toUtc,CancellationToken ct)
    {
        ValidateRange(fromUtc,toUtc); var scope=await scopes.GetScopeAsync(ct);
        var meter=await scopes.FilterMeters(db.Meters.AsNoTracking(),scope).Where(m=>m.Id==meterId).Select(m=>new{m.Id,m.MeterNumber,Zone=m.Zone.Name}).SingleOrDefaultAsync(ct);
        if(meter is null) throw new NotFoundException("Meter was not found in your authorized scope.");
        var readings=await db.MeterReadings.AsNoTracking().Where(r=>r.MeterId==meterId&&r.Timestamp>=fromUtc&&r.Timestamp<=toUtc).OrderBy(r=>r.Timestamp).Select(r=>new MeterReadingReportDto(r.Timestamp,r.ValueKwh)).ToListAsync(ct);
        return new MeterReportDto(meter.Id,meter.MeterNumber,meter.Zone,fromUtc,toUtc,readings.Sum(r=>r.ValueKwh),readings);
    }

    public async Task<EnterpriseComparisonDto> EnterpriseComparisonAsync(DateTime fromUtc,DateTime toUtc,CancellationToken ct)
    {
        ValidateRange(fromUtc,toUtc); var scope=await scopes.GetScopeAsync(ct);
        if(!scope.IsEnterpriseAdmin) throw new ForbiddenException("Enterprise comparison requires EnterpriseAdmin.");
        var rows=await db.MeterReadings.AsNoTracking().Where(r=>r.Timestamp>=fromUtc&&r.Timestamp<=toUtc)
            .GroupBy(r=>new {r.Meter.ZoneId,r.Meter.Zone.Name,Date=r.Timestamp.Date})
            .Select(g=>new {g.Key.ZoneId,g.Key.Name,g.Key.Date,Total=g.Sum(x=>x.ValueKwh)}).OrderBy(g=>g.ZoneId).ThenBy(g=>g.Date).ToListAsync(ct);
        var zones=rows.GroupBy(x=>new{x.ZoneId,x.Name}).Select(g=>new ZoneComparisonDto(g.Key.ZoneId,g.Key.Name,g.Sum(x=>x.Total),g.Select(x=>new ConsumptionPointDto(DateTime.SpecifyKind(x.Date,DateTimeKind.Utc),x.Total)).ToArray())).ToArray();
        return new EnterpriseComparisonDto(fromUtc,toUtc,zones);
    }

    public async Task<ReportFileDto> ExportAuditLogsAsync(AuditExportFilter filter,CancellationToken ct)
    {
        ValidateRange(filter.FromUtc,filter.ToUtc); var scope=await scopes.GetScopeAsync(ct);
        if(!scope.IsEnterpriseAdmin) throw new ForbiddenException("Audit log export requires EnterpriseAdmin.");
        var q=db.AuditLogs.AsNoTracking().Where(a=>a.TimestampUtc>=filter.FromUtc&&a.TimestampUtc<=filter.ToUtc);
        if(filter.UserId.HasValue) q=q.Where(a=>a.ActorUserId==filter.UserId);
        if(!string.IsNullOrWhiteSpace(filter.Action)) q=q.Where(a=>a.Action==filter.Action);
        if(!string.IsNullOrWhiteSpace(filter.Resource)) q=q.Where(a=>a.Resource==filter.Resource);
        if(!string.IsNullOrWhiteSpace(filter.Status)) q=q.Where(a=>a.Outcome==filter.Status);
        var auditRows=await q.OrderBy(a=>a.TimestampUtc).Select(a=>new{a.TimestampUtc,a.ActorUserId,a.Action,a.Resource,a.ResourceId,a.Outcome}).ToListAsync(ct);
        var rows=auditRows.Select(a=>new[]{a.TimestampUtc.ToString("O"),a.ActorUserId?.ToString()??"",a.Action,a.Resource,a.ResourceId??"",a.Outcome}).ToList();
        rows.Insert(0,new[]{"Timestamp UTC","User ID","Action","Resource","Resource ID","Status"});
        return File(filter.Format,"audit-logs",rows,"Audit Logs",$"Enterprise; filters: user={filter.UserId}; action={filter.Action}; resource={filter.Resource}; status={filter.Status}",filter.FromUtc,filter.ToUtc);
    }

    public async Task<ReportFileDto> BillPdfAsync(Guid billId,CancellationToken ct)
    {
        var scope=await scopes.GetScopeAsync(ct);
        var bill=await scopes.FilterBills(db.Bills.AsNoTracking(),scope).Where(b=>b.Id==billId).Select(b=>new
        {b.Month,b.Amount,b.DueDate,Status=b.Status.ToString(),b.Meter.MeterNumber,Zone=b.Meter.Zone.Name,Days=b.BillDays.OrderBy(d=>d.Date).Select(d=>new{d.Date,d.Reading,d.Consumption,d.Cost}).ToList()}).SingleOrDefaultAsync(ct);
        if(bill is null) throw new NotFoundException("Bill was not found in your authorized scope.");
        var days=bill.Days.Select(d=>new[]{d.Date.ToString("yyyy-MM-dd"),d.Reading.ToString(CultureInfo.InvariantCulture),d.Consumption.ToString(CultureInfo.InvariantCulture),d.Cost.ToString(CultureInfo.InvariantCulture)}).Prepend(new[]{"Date","Reading","Consumption","Cost (stored)"}).ToArray();
        return new ReportFileDto(Pdf("Bill Statement",$"Period: {bill.Month}; Zone: {bill.Zone}; Meter: {bill.MeterNumber}; Status: {bill.Status}; Due: {bill.DueDate:yyyy-MM-dd}; Amount: {bill.Amount.ToString(CultureInfo.InvariantCulture)}","BillDay detail (stored)",DateTime.UtcNow,days),"application/pdf",$"bill-{billId}.pdf");
    }

    private static void ValidateRange(DateTime from,DateTime to)
    {
        if(from.Kind!=DateTimeKind.Utc||to.Kind!=DateTimeKind.Utc||from>to||to-from>TimeSpan.FromDays(366*5)) throw new ValidationException("Provide a valid UTC date range no longer than five years.");
    }
    private static ReportFileDto File(string format,string name,IReadOnlyList<string[]> rows,string title,string context,DateTime from,DateTime to)
    {
        if(format.Equals("csv",StringComparison.OrdinalIgnoreCase))
        {
            var csv=string.Join("\r\n",rows.Select(r=>string.Join(",",r.Select(Csv))));
            return new ReportFileDto(new UTF8Encoding(true).GetBytes(csv),"text/csv",name+".csv");
        }
        if(!format.Equals("pdf",StringComparison.OrdinalIgnoreCase)) throw new ValidationException("Format must be csv or pdf.");
        return new ReportFileDto(Pdf(title,$"Period: {from:yyyy-MM-dd} to {to:yyyy-MM-dd} UTC; {context}","Trend",DateTime.UtcNow,rows),"application/pdf",name+".pdf");
    }
    private static string Csv(string value)
    {
        if(value.Length>0&&"=+-@".Contains(value[0])) value="'"+value;
        return "\""+value.Replace("\"","\"\"")+"\"";
    }
    private static byte[] Pdf(string title,string context,string tableTitle,DateTime generated,IReadOnlyList<string[]> rows)
    {
        return Document.Create(container=>container.Page(page=>
        {
            page.Margin(32); page.Header().Text(title).FontSize(20).Bold();
            page.Content().Column(col=>{col.Spacing(8);col.Item().Text(context);col.Item().Text($"Generated (UTC): {generated:O}");col.Item().Text(tableTitle).Bold();
                if(rows.Count>0) col.Item().Table(table=>{var cols=rows.Max(r=>r.Length);table.ColumnsDefinition(d=>{for(var i=0;i<cols;i++)d.RelativeColumn();});
                    foreach(var row in rows){for(var i=0;i<cols;i++){var cell=table.Cell().Border(0.5f).Padding(4).Text(i<row.Length?row[i]:"");if(ReferenceEquals(row,rows[0]))cell.Bold();}}});});
            page.Footer().AlignCenter().Text("MDMS");
        })).GeneratePdf();
    }
}
