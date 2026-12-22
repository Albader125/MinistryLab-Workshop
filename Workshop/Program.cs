using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using MinistryLab.Api;
using MinistryLab.Components;
using MinistryLab.Data;
using MinistryLab.Database;
using MinistryLab.Services;

var builder = WebApplication.CreateBuilder(args);
// Interactive Server runs component event handlers in ASP.NET Core and sends UI updates to the browser.
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var connectionString = builder.Configuration.GetConnectionString("MinistryLab")
    ?? throw new InvalidOperationException("Connection string 'MinistryLab' is required.");
builder.Services.AddDbContextFactory<WorkshopDbContext>(options => options.UseSqlServer(connectionString));
// Each Blazor circuit gets a database-backed ledger scoped to its dependency-injection scope.
builder.Services.AddScoped<ILedger, EfLedger>();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WorkshopDbContext>();
    if (!await db.Database.CanConnectAsync())
        throw new InvalidOperationException("Cannot connect to MinistryLab. Verify the SQL Server instance and database settings.");
    await DatabaseSeeder.SeedAsync(db);
}

app.UseAntiforgery();
app.MapStaticAssets();
// The browser downloads CSV through a normal HTTP request, independently of the interactive circuit.
app.MapGet("/reports/summary.csv", SummaryExport.Download);
app.MapWorkshopApi();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
