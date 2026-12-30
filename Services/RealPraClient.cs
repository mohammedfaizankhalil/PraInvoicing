using System.Text;
using System.Text.Json;
using PraInvoicing.Web.Models;

namespace PraInvoicing.Web.Services;

public class RealPraClient : IPraClient
{
    private readonly HttpClient _http;

    public RealPraClient(HttpClient http)
    {
        _http = http;
        _http.Timeout = TimeSpan.FromSeconds(15);
    }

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
            PaymentMode = invoice.PaymentMode == "Card" ? 2 : 1,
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

        try
        {
            using var content = new StringContent(requestJson, Encoding.UTF8, "application/json");
            var response = await _http.PostAsync(settings.ApiBaseUrl, content);
            var responseJson = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return new PraResponse(
                    false,
                    null,
                    requestJson,
                    responseJson,
                    $"HTTP {(int)response.StatusCode}");
            }

            using var doc = JsonDocument.Parse(responseJson);
            var invoiceNum = doc.RootElement.TryGetProperty("InvoiceNumber", out var prop)
                ? prop.GetString()
                : null;

            if (string.IsNullOrWhiteSpace(invoiceNum))
                return new PraResponse(
                    false,
                    null,
                    requestJson,
                    responseJson,
                    "Missing InvoiceNumber in PRA response.");

            return new PraResponse(true, invoiceNum, requestJson, responseJson);
        }
        catch (Exception ex)
        {
            return new PraResponse(false, null, requestJson, "", ex.Message);
        }
    }
}
