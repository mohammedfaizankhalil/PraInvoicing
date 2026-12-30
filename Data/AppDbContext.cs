using Microsoft.EntityFrameworkCore;
using PraInvoicing.Web.Models;

namespace PraInvoicing.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<AppSettings> Settings => Set<AppSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppSettings>().HasData(new AppSettings
        {
            Id = 1,
            BusinessName = "Demo Service Office",
            Address = "Lahore, Punjab",
            Pntn = "0000000-0",
            PosId = "TEST-POS-001",
            UseMockMode = true,
            DefaultCashTaxRate = 16m,
            DefaultCardTaxRate = 8m
        });
    }
}
