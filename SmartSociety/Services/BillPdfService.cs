using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SmartSociety.Models;

namespace SmartSociety.Services
{
    public class BillPdfService
    {
        public byte[] GenerateBillPdf(MaintenanceBill bill)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(10));

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("SmartSociety")
                                    .FontSize(22).Bold()
                                    .FontColor(Color.FromHex("#2563eb"));
                                c.Item().Text("Society Management Platform")
                                    .FontSize(9).FontColor(Color.FromHex("#94a3b8"));
                            });
                            row.ConstantItem(120).AlignRight().Column(c =>
                            {
                                c.Item().Background(Color.FromHex("#2563eb"))
                                    .Padding(8).AlignCenter()
                                    .Text("MAINTENANCE BILL")
                                    .FontSize(9).Bold().FontColor(Colors.White);
                                c.Item().Border(1).BorderColor(Color.FromHex("#e2e8f0"))
                                    .Padding(6).AlignCenter()
                                    .Text($"#{bill.BillId}")
                                    .FontSize(14).Bold().FontColor(Color.FromHex("#0f172a"));
                            });
                        });
                        col.Item().PaddingTop(8)
                            .LineHorizontal(1.5f)
                            .LineColor(Color.FromHex("#2563eb"));
                    });

                    page.Content().PaddingVertical(20).Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("BILLED TO")
                                    .FontSize(8).Bold()
                                    .FontColor(Color.FromHex("#94a3b8"))
                                    .LetterSpacing(1);
                                c.Item().PaddingTop(4)
                                    .Text(bill.Flat != null
                                        ? $"Block {bill.Flat.BlockName} — Flat {bill.Flat.FlatNumber}"
                                        : "—")
                                    .FontSize(14).Bold().FontColor(Color.FromHex("#0f172a"));
                                c.Item().Text($"Occupancy: {bill.Flat?.OccupancyType ?? "—"}")
                                    .FontSize(9).FontColor(Color.FromHex("#64748b"));
                            });
                            row.ConstantItem(160).Column(c =>
                            {
                                c.Item().Row(r =>
                                {
                                    r.RelativeItem().Text("Issue Date")
                                        .FontSize(9).FontColor(Color.FromHex("#94a3b8"));
                                    r.RelativeItem().AlignRight()
                                        .Text(DateTime.Today.ToString("dd MMM yyyy"))
                                        .FontSize(9).Bold();
                                });
                                c.Item().PaddingTop(4).Row(r =>
                                {
                                    r.RelativeItem().Text("Due Date")
                                        .FontSize(9).FontColor(Color.FromHex("#94a3b8"));
                                    r.RelativeItem().AlignRight()
                                        .Text(bill.DueDate.ToString("dd MMM yyyy"))
                                        .FontSize(9).Bold()
                                        .FontColor(bill.DueDate < DateTime.Today && bill.PaymentStatus != "Paid"
                                            ? Color.FromHex("#dc2626")
                                            : Color.FromHex("#0f172a"));
                                });
                                c.Item().PaddingTop(4).Row(r =>
                                {
                                    r.RelativeItem().Text("Status")
                                        .FontSize(9).FontColor(Color.FromHex("#94a3b8"));
                                    r.RelativeItem().AlignRight()
                                        .Text(bill.PaymentStatus ?? "Pending")
                                        .FontSize(9).Bold()
                                        .FontColor(bill.PaymentStatus == "Paid"
                                            ? Color.FromHex("#059669")
                                            : Color.FromHex("#d97706"));
                                });
                            });
                        });

                        col.Item().PaddingTop(24).Text("CHARGES BREAKDOWN")
                            .FontSize(8).Bold()
                            .FontColor(Color.FromHex("#94a3b8"))
                            .LetterSpacing(1);

                        col.Item().PaddingTop(8).Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.RelativeColumn(4);
                                cols.RelativeColumn(1);
                                cols.RelativeColumn(2);
                            });

                            static IContainer HeaderCell(IContainer c) =>
                                c.Background(Color.FromHex("#0f172a")).Padding(10);

                            table.Header(header =>
                            {
                                header.Cell().Element(HeaderCell)
                                    .Text("Description").FontSize(9).Bold().FontColor(Colors.White);
                                header.Cell().Element(HeaderCell)
                                    .AlignCenter().Text("Qty").FontSize(9).Bold().FontColor(Colors.White);
                                header.Cell().Element(HeaderCell)
                                    .AlignRight().Text("Amount").FontSize(9).Bold().FontColor(Colors.White);
                            });

                            static IContainer RowCell(IContainer c, bool alt) =>
                                c.Background(alt ? Color.FromHex("#f8fafc") : Colors.White)
                                 .BorderBottom(1).BorderColor(Color.FromHex("#e2e8f0"))
                                 .Padding(10);

                            table.Cell().Element(c => RowCell(c, false)).Text("Water Charges").FontSize(10);
                            table.Cell().Element(c => RowCell(c, false)).AlignCenter().Text("1").FontSize(10);
                            table.Cell().Element(c => RowCell(c, false)).AlignRight().Text($"Rs. {bill.WaterCharges:N2}").FontSize(10);

                            table.Cell().Element(c => RowCell(c, true)).Text("Security Charges").FontSize(10);
                            table.Cell().Element(c => RowCell(c, true)).AlignCenter().Text("1").FontSize(10);
                            table.Cell().Element(c => RowCell(c, true)).AlignRight().Text($"Rs. {bill.SecurityCharges:N2}").FontSize(10);

                            table.Cell().Element(c => RowCell(c, false)).Text("Repair / Maintenance Charges").FontSize(10);
                            table.Cell().Element(c => RowCell(c, false)).AlignCenter().Text("1").FontSize(10);
                            table.Cell().Element(c => RowCell(c, false)).AlignRight().Text($"Rs. {bill.RepairCharges:N2}").FontSize(10);

                            table.Cell().ColumnSpan(2)
                                .Background(Color.FromHex("#f0fdf4"))
                                .BorderBottom(2).BorderColor(Color.FromHex("#059669"))
                                .Padding(10)
                                .Text("TOTAL AMOUNT DUE")
                                .FontSize(11).Bold().FontColor(Color.FromHex("#065f46"));

                            table.Cell()
                                .Background(Color.FromHex("#f0fdf4"))
                                .BorderBottom(2).BorderColor(Color.FromHex("#059669"))
                                .Padding(10).AlignRight()
                                .Text($"Rs. {bill.AmountDue:N2}")
                                .FontSize(13).Bold().FontColor(Color.FromHex("#059669"));
                        });

                        if (bill.PaymentStatus == "Paid")
                        {
                            col.Item().PaddingTop(20).AlignRight()
                                .Border(3).BorderColor(Color.FromHex("#059669"))
                                .Padding(10)
                                .Text("PAID IN FULL")
                                .FontSize(14).Bold().FontColor(Color.FromHex("#059669"));
                        }
                        else if (bill.DueDate < DateTime.Today)
                        {
                            col.Item().PaddingTop(20)
                                .Background(Color.FromHex("#fef2f2"))
                                .Border(1).BorderColor(Color.FromHex("#fecaca"))
                                .Padding(12).Column(c =>
                                {
                                    c.Item().Text("OVERDUE NOTICE")
                                        .FontSize(10).Bold().FontColor(Color.FromHex("#dc2626"));
                                    c.Item().PaddingTop(4)
                                        .Text($"This bill was due on {bill.DueDate:dd MMM yyyy}. Please pay immediately.")
                                        .FontSize(9).FontColor(Color.FromHex("#7f1d1d"));
                                });
                        }

                        col.Item().PaddingTop(24)
                            .Background(Color.FromHex("#eff6ff"))
                            .Border(1).BorderColor(Color.FromHex("#bfdbfe"))
                            .Padding(12).Column(c =>
                            {
                                c.Item().Text("Payment Instructions")
                                    .FontSize(9).Bold().FontColor(Color.FromHex("#1e40af"));
                                c.Item().PaddingTop(4)
                                    .Text("Pay through the SmartSociety resident portal. For queries, contact your society office.")
                                    .FontSize(9).FontColor(Color.FromHex("#1e3a8a"));
                            });
                    });

                    page.Footer().BorderTop(1).BorderColor(Color.FromHex("#e2e8f0"))
                        .PaddingTop(8).Row(row =>
                        {
                            row.RelativeItem().Text("SmartSociety — Community Management Platform")
                                .FontSize(8).FontColor(Color.FromHex("#94a3b8"));
                            row.RelativeItem().AlignRight()
                                .Text($"Generated {DateTime.Now:dd MMM yyyy HH:mm}")
                                .FontSize(8).FontColor(Color.FromHex("#94a3b8"));
                        });
                });
            });

            return document.GeneratePdf();
        }
    }
}
