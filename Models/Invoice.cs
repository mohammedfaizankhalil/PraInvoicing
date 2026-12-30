using System.ComponentModel.DataAnnotations;

namespace PraInvoicing.Web.Models;

public enum SyncStatus
{
    Pending,
    Synced,
    Failed
}

public class Invoice
{
    public int Id { get; set; }

    [Required]
    public string Usin { get; set; } = string.Empty;

    public DateTime InvoiceDate { get; set; } = DateTime.Now;

    [Required]
    public string CustomerName { get; set; } = "Walk-in Customer";

    public string? BuyerNtnOrCnic { get; set; }

    [Required]
    public string ServiceDescription { get; set; } = string.Empty;

    public string PaymentMode { get; set; } = "Cash";

    public decimal BaseAmount { get; set; }
    public decimal TaxRatePercent { get; set; } = 16m;
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }

    public int InvoiceType { get; set; } = 1;
    public string? RefUsin { get; set; }

    public SyncStatus Status { get; set; } = SyncStatus.Pending;
    public string? PraInvoiceNumber { get; set; }
    public string? RawRequestJson { get; set; }
    public string? RawResponseJson { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? SyncedAt { get; set; }
}
