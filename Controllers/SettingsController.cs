using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PraInvoicing.Web.Data;
using PraInvoicing.Web.Models;

namespace PraInvoicing.Web.Controllers;

public class SettingsController : Controller
{
    private readonly AppDbContext _db;

    public SettingsController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var settings = await _db.Settings.FirstAsync();
        return View(settings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(AppSettings updated)
    {
        var settings = await _db.Settings.FirstAsync();
        settings.BusinessName = updated.BusinessName;
        settings.Address = updated.Address;
        settings.Pntn = updated.Pntn;
        settings.PosId = updated.PosId;
        settings.ApiBaseUrl = updated.ApiBaseUrl;
        settings.UseMockMode = updated.UseMockMode;
        settings.DefaultCashTaxRate = updated.DefaultCashTaxRate;
        settings.DefaultCardTaxRate = updated.DefaultCardTaxRate;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Settings saved successfully.";
        return RedirectToAction(nameof(Index));
    }
}
