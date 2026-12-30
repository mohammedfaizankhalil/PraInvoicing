using Microsoft.EntityFrameworkCore;
using PraInvoicing.Web.Data;
using PraInvoicing.Web.Models;

namespace PraInvoicing.Web.Services;

public class PraSyncBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PraSyncBackgroundService> _logger;

    public PraSyncBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<PraSyncBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var praClient = scope.ServiceProvider.GetRequiredService<IPraClient>();

                var settings = await db.Settings.FirstOrDefaultAsync(stoppingToken);
                if (settings != null)
                {
                    var pending = await db.Invoices
                        .Where(i => i.Status == SyncStatus.Pending || i.Status == SyncStatus.Failed)
                        .OrderBy(i => i.Id)
                        .Take(20)
                        .ToListAsync(stoppingToken);

                    foreach (var invoice in pending)
                    {
                        var result = await praClient.SubmitInvoiceAsync(invoice, settings);
                        invoice.RawRequestJson = result.RawRequestJson;
                        invoice.RawResponseJson = result.RawResponseJson;

                        if (result.Success)
                        {
                            invoice.Status = SyncStatus.Synced;
                            invoice.PraInvoiceNumber = result.PraInvoiceNumber;
                            invoice.SyncedAt = DateTime.Now;
                            invoice.ErrorMessage = null;
                        }
                        else
                        {
                            invoice.Status = SyncStatus.Failed;
                            invoice.ErrorMessage = result.ErrorMessage;
                        }
                    }

                    if (pending.Count > 0)
                        await db.SaveChangesAsync(stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in PRA background sync worker.");
            }

            await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
        }
    }
}
