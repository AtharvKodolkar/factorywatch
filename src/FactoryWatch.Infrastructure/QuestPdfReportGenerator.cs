using FactoryWatch.Application;
using FactoryWatch.Domain;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FactoryWatch.Infrastructure;

public class QuestPdfReportGenerator : IReportGenerator
{
    static QuestPdfReportGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generate(IReadOnlyList<Reading> readings)
    {
        var generated = DateTime.Now;
        var alerts = readings.Count(r => r.IsAlert);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Text("FactoryWatch - Sensor Readings Report").FontSize(18).Bold();
                    col.Item().Text($"Generated: {generated:yyyy-MM-dd HH:mm:ss}");
                    col.Item().Text($"Readings: {readings.Count}    Alerts: {alerts}");
                });

                page.Content().PaddingVertical(10).Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(130);
                        c.RelativeColumn();
                        c.ConstantColumn(60);
                        c.RelativeColumn(2);
                    });

                    table.Header(h =>
                    {
                        h.Cell().Element(HeaderCell).Text("Timestamp");
                        h.Cell().Element(HeaderCell).Text("Sensor");
                        h.Cell().Element(HeaderCell).Text("Value");
                        h.Cell().Element(HeaderCell).Text("Status");
                    });

                    foreach (var r in readings)
                    {
                        var local = DateTime.SpecifyKind(r.Timestamp, DateTimeKind.Utc).ToLocalTime();
                        table.Cell().Element(BodyCell).Text($"{local:yyyy-MM-dd HH:mm:ss}");
                        table.Cell().Element(BodyCell).Text(r.SensorId);
                        table.Cell().Element(BodyCell).Text($"{r.Value:0.0}");
                        if (r.IsAlert)
                            table.Cell().Element(BodyCell).Text($"ALERT: {r.AlertMessage}").FontColor(Colors.Red.Medium);
                        else
                            table.Cell().Element(BodyCell).Text("OK");
                    }
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span(" of ");
                    x.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static IContainer HeaderCell(IContainer c) =>
        c.Background(Colors.Grey.Lighten2).Padding(4).DefaultTextStyle(x => x.SemiBold());

    private static IContainer BodyCell(IContainer c) =>
        c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4);
}
