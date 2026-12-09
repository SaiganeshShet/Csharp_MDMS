using MDMS.Application.DTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MDMS.API.Services;

public sealed class ZoneReportPdfRenderer
{
    public byte[] Render(ZoneReportDto report,DateTime from,DateTime to)
    {
        QuestPDF.Settings.License=LicenseType.Community;
        return Document.Create(doc=>doc.Page(page=>
        {
            page.Margin(36);page.Size(PageSizes.A4);page.DefaultTextStyle(x=>x.FontSize(10));
            page.Header().Column(c=>{c.Item().Text("MDMS Zone Consumption Report").FontSize(20).Bold().FontColor(Colors.Blue.Medium);c.Item().Text($"Context: {report.ZoneName}{(report.MeterNumber is null?"":" · Meter "+report.MeterNumber)}");c.Item().Text($"Period: {from:dd MMM yyyy} – {to:dd MMM yyyy} · Generated UTC: {DateTime.UtcNow:yyyy-MM-dd HH:mm}");});
            page.Content().PaddingVertical(18).Column(c=>{c.Item().Text($"Total {report.TotalKwh:N2} kWh · Average {report.AverageKwh:N2} kWh/day · Meters {report.MeterCount}").Bold();c.Item().PaddingTop(12).Table(t=>{t.ColumnsDefinition(cols=>{cols.RelativeColumn(2);cols.RelativeColumn(1);});t.Header(h=>{h.Cell().Element(Cell).Text("Date").Bold();h.Cell().Element(Cell).AlignRight().Text("Consumption kWh").Bold();});for(var i=0;i<report.Labels.Length;i++){t.Cell().Element(Cell).Text(report.Labels[i]);t.Cell().Element(Cell).AlignRight().Text(report.Values[i].ToString("N2"));}});});
            page.Footer().AlignRight().Text(x=>{x.Span("Generated ");x.Span(DateTime.UtcNow.ToString("u")).FontColor(Colors.Grey.Darken1);});
        })).GeneratePdf();
    }
    private static IContainer Cell(IContainer c)=>c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);
}
