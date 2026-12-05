using FactoryWatch.Application;
using FactoryWatch.Domain;

namespace FactoryWatch.Api;

public class SimulatorState
{
    public bool Running { get; set; } = true;
}

public class SensorSimulator : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly SimulatorState _state;
    private readonly ISensorCatalog _catalog;
    private readonly ILogger<SensorSimulator> _log;
    private readonly Random _rnd = new();
    private readonly Dictionary<string, double> _values;

    public SensorSimulator(IServiceScopeFactory scopes, SimulatorState state, ISensorCatalog catalog, ILogger<SensorSimulator> log)
    {
        _scopes = scopes;
        _state = state;
        _catalog = catalog;
        _log = log;
        _values = catalog.All.ToDictionary(s => s.Id, s => s.Nominal);
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (_state.Running) await TickAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "Simulator tick failed");
            }

            try { await Task.Delay(TimeSpan.FromSeconds(2), ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<ReadingService>();

        foreach (var s in _catalog.All)
        {
            // drift toward the nominal value with noise
            var v = _values[s.Id];
            v += (s.Nominal - v) * 0.1 + (_rnd.NextDouble() - 0.5) * s.Noise;

            // occasional fault: push the value outside the alert range
            if (_rnd.NextDouble() < 0.02)
            {
                var span = s.Max - s.Min;
                var high = s.Min <= 0 || _rnd.NextDouble() < 0.6;
                v = high
                    ? s.Max + span * (0.05 + _rnd.NextDouble() * 0.15)
                    : s.Min - span * (0.05 + _rnd.NextDouble() * 0.15);
            }

            v = Math.Max(0, v);
            _values[s.Id] = v;

            await svc.IngestAsync(new CreateReadingRequest(s.Id, Math.Round(v, 1)), ct);
        }
    }
}
