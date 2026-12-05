using System.Security.Cryptography;
using System.Text;
using FactoryWatch.Api;
using FactoryWatch.Application;
using FactoryWatch.Domain;
using FactoryWatch.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Hosting platforms (Render etc.) tell the app which port to use via PORT
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddInfrastructure("Data Source=factorywatch.db");
builder.Services.AddSingleton<ISensorCatalog, DefaultSensorCatalog>();
builder.Services.AddSingleton<IAlertRule, SensorThresholdRule>();
builder.Services.AddScoped<ReadingService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddSingleton<SimulatorState>();
builder.Services.AddHostedService<SensorSimulator>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var adminKey = builder.Configuration["ADMIN_KEY"];
var app = builder.Build();

// No ADMIN_KEY set: allowed only in Development (local runs). In production, changes are refused.
bool IsAuthorized(HttpRequest req)
{
    if (string.IsNullOrEmpty(adminKey)) return app.Environment.IsDevelopment();
    if (!req.Headers.TryGetValue("X-Admin-Key", out var sent)) return false;
    return CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(sent.ToString()), Encoding.UTF8.GetBytes(adminKey));
}

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();

app.UseSwagger();
app.UseSwaggerUI();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok("ok"));

var api = app.MapGroup("/api");

api.MapPost("/readings", async (CreateReadingRequest req, HttpRequest http, ReadingService svc, CancellationToken ct) =>
{
    if (!IsAuthorized(http)) return Results.Unauthorized();
    try
    {
        var r = await svc.IngestAsync(req, ct);
        return Results.Created($"/api/readings/{r.Id}", r);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

api.MapGet("/readings", (ReadingService svc, string? sensorId, int page = 1, int pageSize = 50, CancellationToken ct = default)
    => svc.GetAsync(sensorId, page, pageSize, ct));

api.MapGet("/alerts", (ReadingService svc, int limit = 50, CancellationToken ct = default)
    => svc.GetAlertsAsync(limit, ct));

api.MapGet("/sensors/status", (ReadingService svc, CancellationToken ct)
    => svc.GetSensorStatusAsync(ct));

api.MapDelete("/readings", async (HttpRequest http, ReadingService svc, CancellationToken ct) =>
{
    if (!IsAuthorized(http)) return Results.Unauthorized();
    return Results.Ok(new { deleted = await svc.ClearAsync(ct) });
});

api.MapGet("/readings/report.pdf", async (ReportService reports, string? sensorId, CancellationToken ct) =>
{
    var pdf = await reports.BuildPdfAsync(sensorId, ct);
    var tag = string.IsNullOrWhiteSpace(sensorId) ? "all" : sensorId;
    return Results.File(pdf, "application/pdf", $"factorywatch-{tag}-{DateTime.Now:yyyyMMdd-HHmmss}.pdf");
});

api.MapGet("/simulator", (SimulatorState s) => Results.Ok(new { running = s.Running }));

api.MapPost("/simulator/start", (HttpRequest http, SimulatorState s) =>
{
    if (!IsAuthorized(http)) return Results.Unauthorized();
    s.Running = true;
    return Results.Ok(new { running = true });
});

api.MapPost("/simulator/stop", (HttpRequest http, SimulatorState s) =>
{
    if (!IsAuthorized(http)) return Results.Unauthorized();
    s.Running = false;
    return Results.Ok(new { running = false });
});

app.Run();
