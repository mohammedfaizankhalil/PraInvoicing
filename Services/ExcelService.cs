using ClosedXML.Excel;
using PraInvoicing.Web.Models;

namespace PraInvoicing.Web.Services;

public class ExcelService
{
    public List<Invoice> ImportInvoices(Stream excelStream, decimal defaultCashTax, decimal defaultCardTax)
    {
        var invoices = new List<Invoice>();
        using var workbook = new XLWorkbook(excelStream);
        var sheet = workbook.Worksheet(1);
        var rows = sheet.RangeUsed()?.RowsUsed().Skip(1);

        if (rows == null) return invoices;

        foreach (var row in rows)
        {
            var service = row.Cell(4).GetString().Trim();
            if (string.IsNullOrWhiteSpace(service)) continue;

            var baseAmount = row.Cell(5).TryGetValue<decimal>(out var amt) ? amt : 0m;
            var paymentMode = row.Cell(6).GetString().Trim();
            if (string.IsNullOrWhiteSpace(paymentMode)) paymentMode = "Cash";

            var taxRate = row.Cell(7).TryGetValue<decimal>(out var tr)
                ? tr
                : (paymentMode.Equals("Card", StringComparison.OrdinalIgnoreCase) ? defaultCardTax : defaultCashTax);

            var taxAmount = Math.Round(baseAmount * (taxRate / 100m), 2);

            invoices.Add(new Invoice
            {
                Usin = $"INV-{DateTime.Now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString()[..4].ToUpper()}",
                InvoiceDate = row.Cell(1).TryGetValue<DateTime>(out var dt) ? dt : DateTime.Now,
                CustomerName = string.IsNullOrWhiteSpace(row.Cell(2).GetString())
                    ? "Walk-in Customer"
                    : row.Cell(2).GetString().Trim(),
                BuyerNtnOrCnic = row.Cell(3).GetString().Trim(),
                ServiceDescription = service,
                PaymentMode = paymentMode,
                BaseAmount = baseAmount,
                TaxRatePercent = taxRate,
                TaxAmount = taxAmount,
                TotalAmount = baseAmount + taxAmount,
                Status = SyncStatus.Pending
            });
        }

        return invoices;
    }

    public byte[] ExportInvoices(IEnumerable<Invoice> invoices)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Invoices");

        string[] headers =
        {
            "USIN", "Date", "Customer", "Buyer NTN/CNIC", "Service",
            "Payment Mode", "Base Amount", "Tax %", "Tax Amount", "Total Amount",
            "Status", "PRA Invoice Number", "Synced At"
        };

        for (int i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];

        int r = 2;
        foreach (var inv in invoices)
        {
            sheet.Cell(r, 1).Value = inv.Usin;
            sheet.Cell(r, 2).Value = inv.InvoiceDate.ToString("yyyy-MM-dd HH:mm");
            sheet.Cell(r, 3).Value = inv.CustomerName;
            sheet.Cell(r, 4).Value = inv.BuyerNtnOrCnic ?? "";
            sheet.Cell(r, 5).Value = inv.ServiceDescription;
            sheet.Cell(r, 6).Value = inv.PaymentMode;
            sheet.Cell(r, 7).Value = inv.BaseAmount;
            sheet.Cell(r, 8).Value = inv.TaxRatePercent;
            sheet.Cell(r, 9).Value = inv.TaxAmount;
            sheet.Cell(r, 10).Value = inv.TotalAmount;
            sheet.Cell(r, 11).Value = inv.Status.ToString();
            sheet.Cell(r, 12).Value = inv.PraInvoiceNumber ?? "";
            sheet.Cell(r, 13).Value = inv.SyncedAt?.ToString("yyyy-MM-dd HH:mm") ?? "";
            r++;
        }

        sheet.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] GenerateSampleTemplate()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("ImportTemplate");

        string[] headers =
        {
            "Date (YYYY-MM-DD)", "CustomerName", "BuyerNTN", "Service",
            "BaseAmount", "PaymentMode (Cash/Card)", "TaxRatePercent (optional)"
        };

        for (int i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];

        sheet.Cell(2, 1).Value = DateTime.Today.ToString("yyyy-MM-dd");
        sheet.Cell(2, 2).Value = "Ali Traders";
        sheet.Cell(2, 3).Value = "1234567-8";
        sheet.Cell(2, 4).Value = "Consulting Service";
        sheet.Cell(2, 5).Value = 10000;
        sheet.Cell(2, 6).Value = "Cash";
        sheet.Cell(2, 7).Value = 16;

        sheet.Cell(3, 1).Value = DateTime.Today.ToString("yyyy-MM-dd");
        sheet.Cell(3, 2).Value = "Walk-in Customer";
        sheet.Cell(3, 3).Value = "";
        sheet.Cell(3, 4).Value = "Standard Service";
        sheet.Cell(3, 5).Value = 5000;
        sheet.Cell(3, 6).Value = "Card";
        sheet.Cell(3, 7).Value = 8;

        sheet.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }
}
