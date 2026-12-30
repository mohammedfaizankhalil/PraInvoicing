using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PraInvoicing.Web.Data;
using PraInvoicing.Web.Models;
using PraInvoicing.Web.Services;

namespace PraInvoicing.Web.Controllers;

public class InvoicesController : Controller
{
    private readonly AppDbContext _db;
    private readonly IPraClient _praClient;
    private readonly QrCodeService _qrService;
    private readonly ExcelService _excelService;

    public InvoicesController(
        AppDbContext db,
        IPraClient praClient,
        QrCodeService qrService,
        ExcelService excelService)
    {
        _db = db;
        _praClient = praClient;
        _qrService = qrService;
        _excelService = excelService;
    }

    public async Task<IActionResult> Index()
    {
        var invoices = await _db.Invoices
            .OrderByDescending(i => i.Id)
            .ToListAsync();

        ViewBag.PendingCount = invoices.Count(i =>
            i.Status == SyncStatus.Pending || i.Status == SyncStatus.Failed);
        ViewBag.SyncedCount = invoices.Count(i => i.Status == SyncStatus.Synced);
        return View(invoices);
    }

    public async Task<IActionResult> Create()
    {
        var settings = await _db.Settings.FirstAsync();
        ViewBag.CashTax = settings.DefaultCashTaxRate;
        ViewBag.CardTax = settings.DefaultCardTaxRate;
        return View(new Invoice { TaxRatePercent = settings.DefaultCashTaxRate });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Invoice invoice)
    {
        invoice.Usin = $"INV-{DateTime.Now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString()[..4].ToUpper()}";
        invoice.TaxAmount = Math.Round(invoice.BaseAmount * (invoice.TaxRatePercent / 100m), 2);
        invoice.TotalAmount = invoice.BaseAmount + invoice.TaxAmount;
        invoice.Status = SyncStatus.Pending;

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Invoice {invoice.Usin} saved as Pending.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sync(int id)
    {
        var invoice = await _db.Invoices.FindAsync(id);
        if (invoice == null) return NotFound();

        var settings = await _db.Settings.FirstAsync();
        var result = await _praClient.SubmitInvoiceAsync(invoice, settings);

        invoice.RawRequestJson = result.RawRequestJson;
        invoice.RawResponseJson = result.RawResponseJson;

        if (result.Success)
        {
            invoice.Status = SyncStatus.Synced;
            invoice.PraInvoiceNumber = result.PraInvoiceNumber;
            invoice.SyncedAt = DateTime.Now;
            invoice.ErrorMessage = null;
            TempData["Success"] = $"Synced! PRA Invoice #: {result.PraInvoiceNumber}";
        }
        else
        {
            invoice.Status = SyncStatus.Failed;
            invoice.ErrorMessage = result.ErrorMessage;
            TempData["Error"] = $"Sync failed: {result.ErrorMessage}";
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncAll()
    {
        var pending = await _db.Invoices
            .Where(i => i.Status == SyncStatus.Pending || i.Status == SyncStatus.Failed)
            .ToListAsync();

        var settings = await _db.Settings.FirstAsync();
        int synced = 0;

        foreach (var invoice in pending)
        {
            var result = await _praClient.SubmitInvoiceAsync(invoice, settings);
            invoice.RawRequestJson = result.RawRequestJson;
            invoice.RawResponseJson = result.RawResponseJson;

            if (result.Success)
            {
                invoice.Status = SyncStatus.Synced;
                invoice.PraInvoiceNumber = result.PraInvoiceNumber;
                invoice.SyncedAt = DateTime.Now;
                invoice.ErrorMessage = null;
                synced++;
            }
            else
            {
                invoice.Status = SyncStatus.Failed;
                invoice.ErrorMessage = result.ErrorMessage;
            }
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Synced {synced} of {pending.Count} invoice(s).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var original = await _db.Invoices.FindAsync(id);
        if (original == null) return NotFound();

        if (original.Status != SyncStatus.Synced || original.InvoiceType == 3)
        {
            TempData["Error"] = "Only synced sale invoices can be reversed as a credit note.";
            return RedirectToAction(nameof(Index));
        }

        bool alreadyReversed = await _db.Invoices.AnyAsync(i =>
            i.RefUsin == original.Usin && i.InvoiceType == 3);
        if (alreadyReversed)
        {
            TempData["Error"] = $"Invoice {original.Usin} has already been reversed.";
            return RedirectToAction(nameof(Index));
        }

        var creditNote = new Invoice
        {
            Usin = $"CN-{DateTime.Now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString()[..4].ToUpper()}",
            InvoiceDate = DateTime.Now,
            CustomerName = original.CustomerName,
            BuyerNtnOrCnic = original.BuyerNtnOrCnic,
            ServiceDescription = $"RETURN: {original.ServiceDescription}",
            PaymentMode = original.PaymentMode,
            BaseAmount = original.BaseAmount,
            TaxRatePercent = original.TaxRatePercent,
            TaxAmount = original.TaxAmount,
            TotalAmount = original.TotalAmount,
            InvoiceType = 3,
            RefUsin = original.Usin,
            Status = SyncStatus.Pending
        };

        _db.Invoices.Add(creditNote);
        await _db.SaveChangesAsync();

        var settings = await _db.Settings.FirstAsync();
        var result = await _praClient.SubmitInvoiceAsync(creditNote, settings);
        creditNote.RawRequestJson = result.RawRequestJson;
        creditNote.RawResponseJson = result.RawResponseJson;

        if (result.Success)
        {
            creditNote.Status = SyncStatus.Synced;
            creditNote.PraInvoiceNumber = result.PraInvoiceNumber;
            creditNote.SyncedAt = DateTime.Now;
            TempData["Success"] =
                $"Credit Note {creditNote.Usin} synced for {original.Usin}. PRA #: {result.PraInvoiceNumber}";
        }
        else
        {
            creditNote.Status = SyncStatus.Failed;
            creditNote.ErrorMessage = result.ErrorMessage;
            TempData["Error"] =
                $"Credit Note saved as Failed/Pending (will auto-retry): {result.ErrorMessage}";
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportExcel(IFormFile excelFile)
    {
        if (excelFile == null || excelFile.Length == 0)
        {
            TempData["Error"] = "Please choose a valid .xlsx file.";
            return RedirectToAction(nameof(Index));
        }

        var settings = await _db.Settings.FirstAsync();
        using var stream = excelFile.OpenReadStream();
        var imported = _excelService.ImportInvoices(
            stream,
            settings.DefaultCashTaxRate,
            settings.DefaultCardTaxRate);

        if (imported.Count == 0)
        {
            TempData["Error"] = "No valid invoice rows found in the uploaded file.";
            return RedirectToAction(nameof(Index));
        }

        _db.Invoices.AddRange(imported);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Imported {imported.Count} invoice(s) as Pending.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> ExportExcel()
    {
        var invoices = await _db.Invoices
            .OrderByDescending(i => i.Id)
            .ToListAsync();
        var bytes = _excelService.ExportInvoices(invoices);
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"PRA_Invoices_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    public IActionResult DownloadTemplate()
    {
        var bytes = _excelService.GenerateSampleTemplate();
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "PRA_Import_Template.xlsx");
    }

    public async Task<IActionResult> Receipt(int id)
    {
        var invoice = await _db.Invoices.FindAsync(id);
        if (invoice == null) return NotFound();

        var settings = await _db.Settings.FirstAsync();
        ViewBag.Settings = settings;

        var qrText = !string.IsNullOrEmpty(invoice.PraInvoiceNumber)
            ? invoice.PraInvoiceNumber
            : invoice.Usin;

        ViewBag.QrBase64 = _qrService.GenerateBase64Png(qrText);
        return View(invoice);
    }
}
