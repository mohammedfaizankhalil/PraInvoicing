namespace PraInvoicing.Web.Models;

public class AppSettings
{
    public int Id { get; set; } = 1;
    public string BusinessName { get; set; } = "Demo Service Office";
    public string Address { get; set; } = "Lahore, Punjab";
    public string Pntn { get; set; } = "0000000-0";
    public string PosId { get; set; } = "TEST-POS-001";
    public string ApiBaseUrl { get; set; } = "http://localhost:8524/api/IMSFiscal/GetInvoiceNumberByModel";
    public bool UseMockMode { get; set; } = true;
    public decimal DefaultCashTaxRate { get; set; } = 16m;
    public decimal DefaultCardTaxRate { get; set; } = 8m;
}
