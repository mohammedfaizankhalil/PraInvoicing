using Microsoft.EntityFrameworkCore;
using PraInvoicing.Web.Data;
using PraInvoicing.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=pra_invoicing.db"));

builder.Services.AddHttpClient<RealPraClient>();
builder.Services.AddScoped<MockPraClient>();
builder.Services.AddScoped<IPraClient>(sp =>
{
    var db = sp.GetRequiredService<AppDbContext>();
    var settings = db.Settings.FirstOrDefault();
    return settings == null || settings.UseMockMode
        ? sp.GetRequiredService<MockPraClient>()
        : sp.GetRequiredService<RealPraClient>();
});
builder.Services.AddSingleton<QrCodeService>();
builder.Services.AddSingleton<ExcelService>();
builder.Services.AddHostedService<PraSyncBackgroundService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Invoices}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
