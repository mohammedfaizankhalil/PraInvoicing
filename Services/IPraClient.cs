using PraInvoicing.Web.Models;

namespace PraInvoicing.Web.Services;

public record PraResponse(
    bool Success,
    string? PraInvoiceNumber,
    string RawRequestJson,
    string RawResponseJson,
    string? ErrorMessage = null
);

public interface IPraClient
{
    Task<PraResponse> SubmitInvoiceAsync(Invoice invoice, AppSettings settings);
}
