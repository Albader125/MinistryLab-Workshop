using MinistryLab.Components;
using MinistryLab.Data;
using MinistryLab.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton<WorkshopStore>();
builder.Services.AddScoped<ILedger, InMemoryLedger>();

var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapGet("/reports/summary.csv", SummaryExport.Download);
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
