using MDMS.Application.DTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MDMS.API.Services;

public sealed class EnterprisePdfRenderer
{
    public byte[] Report(EnterpriseReportDto data,string period)=>Create("Enterprise Zone Comparison",$"Period: {period} · Generated UTC: {DateTime.UtcNow:u}",container=>container.Column(col=>{col.Item().Text($"Total consumption: {data.TotalKwh:N2} kWh").Bold();col.Item().PaddingTop(12).Table(table=>{table.ColumnsDefinition(cols=>{cols.RelativeColumn(2);for(var i=0;i<data.ZoneNames.Length;i++)cols.RelativeColumn();});table.Header(h=>{h.Cell().Element(Cell).Text("Period").Bold();foreach(var zone in data.ZoneNames)h.Cell().Element(Cell).AlignRight().Text(zone).Bold();});for(var r=0;r<data.Labels.Length;r++){var row=r;table.Cell().Element(Cell).Text(data.Labels[row]);for(var z=0;z<data.ZoneNames.Length;z++){var zone=z;table.Cell().Element(Cell).AlignRight().Text(data.Values[zone][row].ToString("N1"));}}});}));
    public byte[] Audit(IReadOnlyList<EnterpriseAuditDto> rows)=>Create("Enterprise Audit Log",$"Generated UTC: {DateTime.UtcNow:u}",container=>container.Column(col=>{foreach(var row in rows){col.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text($"{row.TimestampUtc:u} · {row.User} · {row.Action} · {row.Resource} · {row.Outcome}");}}));
    private static byte[] Create(string title,string subtitle,Action<IContainer> content){QuestPDF.Settings.License=LicenseType.Community;return Document.Create(doc=>doc.Page(page=>{page.Size(PageSizes.A4.Landscape());page.Margin(30);page.DefaultTextStyle(x=>x.FontSize(9));page.Header().Column(col=>{col.Item().Text(title).FontSize(20).Bold().FontColor(Colors.Blue.Medium);col.Item().Text(subtitle);});page.Content().PaddingVertical(16).Element(content);page.Footer().AlignRight().Text("MDMS · Enterprise");})).GeneratePdf();}
    private static IContainer Cell(IContainer c)=>c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4).PaddingHorizontal(3);
}
