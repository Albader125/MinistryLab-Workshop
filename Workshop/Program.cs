using MinistryLab.Components;
using MinistryLab.Data;
using MinistryLab.Services;

var builder = WebApplication.CreateBuilder(args);
// Interactive Server runs component event handlers in ASP.NET Core and sends UI updates to the browser.
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
// All browser tabs share one store for the lifetime of the application process.
builder.Services.AddSingleton<WorkshopStore>();
// Each Blazor circuit gets its own ledger service. Change this registration to swap the storage implementation.
builder.Services.AddScoped<ILedger, InMemoryLedger>();

var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
// The browser downloads CSV through a normal HTTP request, independently of the interactive circuit.
app.MapGet("/reports/summary.csv", SummaryExport.Download);
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
