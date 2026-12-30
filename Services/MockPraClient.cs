using System.Text.Json;
using PraInvoicing.Web.Models;

namespace PraInvoicing.Web.Services;

public class MockPraClient : IPraClient
{
    public async Task<PraResponse> SubmitInvoiceAsync(Invoice invoice, AppSettings settings)
    {
        var payload = new
        {
            POSID = settings.PosId,
            USIN = invoice.Usin,
            DateTime = invoice.InvoiceDate.ToString("yyyy-MM-dd HH:mm:ss"),
            BuyerName = invoice.CustomerName,
            BuyerNTN = invoice.BuyerNtnOrCnic ?? "",
            TotalBillAmount = invoice.TotalAmount,
            TotalSaleValue = invoice.BaseAmount,
            TotalTaxCharged = invoice.TaxAmount,
            PaymentMode = invoice.PaymentMode,
            InvoiceType = invoice.InvoiceType,
            RefUSIN = invoice.RefUsin ?? "",
            Items = new[]
            {
                new
                {
                    ItemCode = "SRV-001",
                    ItemName = invoice.ServiceDescription,
                    Quantity = 1,
                    TaxRate = invoice.TaxRatePercent,
                    SaleValue = invoice.BaseAmount,
                    TaxCharged = invoice.TaxAmount,
                    TotalAmount = invoice.TotalAmount
                }
            }
        };

        var requestJson = JsonSerializer.Serialize(
            payload,
            new JsonSerializerOptions { WriteIndented = true });

        await Task.Delay(150);

        var fakeFiscalNumber = $"PRA-{DateTime.Now:yyyyMMdd}-{Random.Shared.Next(100000, 999999)}";
        var responseObj = new
        {
            InvoiceNumber = fakeFiscalNumber,
            Code = "100",
            Response = "Invoice received successfully (MOCK)"
        };

        var responseJson = JsonSerializer.Serialize(
            responseObj,
            new JsonSerializerOptions { WriteIndented = true });

        return new PraResponse(
            Success: true,
            PraInvoiceNumber: fakeFiscalNumber,
            RawRequestJson: requestJson,
            RawResponseJson: responseJson);
    }
}
