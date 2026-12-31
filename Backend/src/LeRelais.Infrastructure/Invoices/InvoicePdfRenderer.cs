using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using LeRelais.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LeRelais.Infrastructure.Invoices;

public class InvoicePdfRenderer : IInvoicePdfRenderer
{
    static InvoicePdfRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Render(Invoice invoice)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("INVOICE").FontSize(24).Bold();
                            c.Item().Text(invoice.InvoiceNumber).FontSize(12).SemiBold();
                        });
                        row.RelativeItem().AlignRight().Column(c =>
                        {
                            c.Item().Text($"Issue date: {invoice.IssueDate:yyyy-MM-dd}");
                            if (invoice.DueDate.HasValue)
                                c.Item().Text($"Due date: {invoice.DueDate:yyyy-MM-dd}");
                            c.Item().Text($"Currency: {invoice.Currency}");
                            c.Item().Text($"Status: {invoice.Status}");
                        });
                    });
                });

                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("FROM").FontSize(9).Bold().FontColor(Colors.Grey.Darken2);
                            c.Item().Text(invoice.SellerName).SemiBold();
                            if (!string.IsNullOrWhiteSpace(invoice.SellerAddress))
                                c.Item().Text(invoice.SellerAddress);
                            if (!string.IsNullOrWhiteSpace(invoice.SellerTaxId))
                                c.Item().Text($"Tax ID: {invoice.SellerTaxId}");
                        });
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("BILL TO").FontSize(9).Bold().FontColor(Colors.Grey.Darken2);
                            c.Item().Text(invoice.BuyerName).SemiBold();
                            if (!string.IsNullOrWhiteSpace(invoice.BuyerAddress))
                                c.Item().Text(invoice.BuyerAddress);
                            if (!string.IsNullOrWhiteSpace(invoice.BuyerTaxId))
                                c.Item().Text($"Tax ID: {invoice.BuyerTaxId}");
                        });
                    });

                    if (!string.IsNullOrWhiteSpace(invoice.PurchaseOrderNumber))
                    {
                        col.Item().PaddingTop(8)
                            .Text($"PO number: {invoice.PurchaseOrderNumber}")
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                    }

                    col.Item().PaddingVertical(15).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3.5f);
                            columns.RelativeColumn(0.8f);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(1.5f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Text("Product").Bold().FontSize(9);
                            header.Cell().AlignRight().Text("Qty").Bold().FontSize(9);
                            header.Cell().AlignRight().Text("Unit price").Bold().FontSize(9);
                            header.Cell().AlignRight().Text("Total").Bold().FontSize(9);
                        });

                        foreach (var line in invoice.Lines)
                        {
                            table.Cell().Column(c =>
                            {
                                c.Item().Text(line.ProductName).FontSize(10);
                                c.Item().Text(line.ProductSku).FontSize(8).FontColor(Colors.Grey.Medium);
                            });
                            table.Cell().AlignRight().Text(line.Quantity.ToString()).FontSize(10);
                            table.Cell().AlignRight().Text($"{invoice.Currency} {line.UnitPrice:F2}").FontSize(10);
                            table.Cell().AlignRight().Text($"{invoice.Currency} {line.LineTotal:F2}").FontSize(10);
                        }
                    });

                    col.Item().PaddingTop(15).AlignRight().Column(c =>
                    {
                        c.Item().Text($"Subtotal: {invoice.Currency} {invoice.Subtotal:F2}");
                        if (invoice.TaxAmount > 0)
                            c.Item().Text($"Tax: {invoice.Currency} {invoice.TaxAmount:F2}");
                        c.Item().Text($"Total: {invoice.Currency} {invoice.Total:F2}")
                            .FontSize(13).Bold();
                    });

                    col.Item().PaddingTop(24).Column(c =>
                    {
                        c.Item().Text("FISCAL").FontSize(8).Bold().FontColor(Colors.Grey.Medium);
                        c.Item().Text($"Status: {invoice.FiscalStatus}").FontSize(8);
                        if (!string.IsNullOrWhiteSpace(invoice.FiscalDeviceSerial))
                            c.Item().Text($"Device: {invoice.FiscalDeviceSerial}").FontSize(8);
                        if (!string.IsNullOrWhiteSpace(invoice.ReceiptGlobalNo))
                            c.Item().Text($"Receipt: {invoice.ReceiptGlobalNo}").FontSize(8);
                        if (!string.IsNullOrWhiteSpace(invoice.QrCodeUrl))
                            c.Item().Text($"Verify: {invoice.QrCodeUrl}").FontSize(8);
                    });
                });

                page.Footer().AlignCenter()
                    .Text("Generated by Le Relais — B2B trade & delivery")
                    .FontSize(8).FontColor(Colors.Grey.Medium);
            });
        }).GeneratePdf();
    }
}
