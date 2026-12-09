using System.Globalization;
using MDMS.Application.DTOs;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace MDMS.API.Services;

public sealed class BillPdfRenderer
{
    static BillPdfRenderer()=>QuestPDF.Settings.License=LicenseType.Community;
    public byte[] Render(BillDetailsDto bill)
    {
        var generated=DateTime.UtcNow;
        return Document.Create(document=>document.Page(page=>
        {
            page.Margin(32);
            page.Header().Column(column=>{column.Item().Text("MDMS Bill Statement").FontSize(22).Bold();column.Item().Text($"Bill period: {bill.Month}    Zone: {bill.ZoneName}    Meter: {bill.MeterNumber}");column.Item().Text($"Generated (UTC): {generated:O}");});
            page.Content().Column(column=>
            {
                column.Spacing(10);
                column.Item().Text($"Amount: {bill.Amount.ToString("C",CultureInfo.GetCultureInfo("en-IN"))}    Due: {bill.DueDate:yyyy-MM-dd}    Status: {bill.Status}").Bold();
                column.Item().Text("Daily breakdown (stored bill values)").Bold();
                column.Item().Table(table=>
                {
                    table.ColumnsDefinition(columns=>{columns.RelativeColumn(2);columns.RelativeColumn(2);columns.RelativeColumn(2);columns.RelativeColumn(2);});
                    table.Header(header=>{header.Cell().Text("Date").Bold();header.Cell().Text("Reading").Bold();header.Cell().Text("Consumption").Bold();header.Cell().Text("Cost").Bold();});
                    foreach(var day in bill.BillDays){table.Cell().Text(day.Date.ToString("yyyy-MM-dd"));table.Cell().Text(day.Reading.ToString("N2",CultureInfo.InvariantCulture));table.Cell().Text(day.Consumption.ToString("N2",CultureInfo.InvariantCulture));table.Cell().Text(day.Cost.ToString("C",CultureInfo.GetCultureInfo("en-IN")));}
                });
            });
            page.Footer().AlignCenter().Text("MDMS");
        })).GeneratePdf();
    }
}
