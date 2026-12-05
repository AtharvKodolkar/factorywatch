using FactoryWatch.Domain;

namespace FactoryWatch.Application;

public record CreateReadingRequest(string SensorId, double Value);
public record SensorStatus(SensorDefinition Sensor, Reading? Latest);

public interface IReadingRepository
{
    Task AddAsync(Reading reading, CancellationToken ct = default);
    Task<List<Reading>> GetAsync(string? sensorId, int page, int pageSize, CancellationToken ct = default);
    Task<List<Reading>> GetAlertsAsync(int limit, CancellationToken ct = default);
    Task<Reading?> GetLatestAsync(string sensorId, CancellationToken ct = default);
    Task<List<Reading>> GetForReportAsync(int max, string? sensorId, CancellationToken ct = default);
    Task<int> DeleteAllAsync(CancellationToken ct = default);
}

public interface IReportGenerator
{
    byte[] Generate(IReadOnlyList<Reading> readings);
}

public class ReadingService
{
    private readonly IReadingRepository _repo;
    private readonly IEnumerable<IAlertRule> _rules;
    private readonly ISensorCatalog _catalog;

    public ReadingService(IReadingRepository repo, IEnumerable<IAlertRule> rules, ISensorCatalog catalog)
    {
        _repo = repo;
        _rules = rules;
        _catalog = catalog;
    }

    public async Task<Reading> IngestAsync(CreateReadingRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.SensorId))
            throw new ArgumentException("SensorId is required.");

        var id = req.SensorId.Trim();
        var sensor = _catalog.Find(id)
            ?? throw new ArgumentException($"Unknown sensor '{id}'.");

        if (!double.IsFinite(req.Value))
            throw new ArgumentException("Value must be a finite number.");

        var reading = new Reading { SensorId = sensor.Id, Value = req.Value };

        foreach (var rule in _rules)
        {
            var alert = rule.Evaluate(reading);
            if (alert is not null)
            {
                reading.IsAlert = true;
                reading.AlertMessage = alert.Message;
                break;
            }
        }

        await _repo.AddAsync(reading, ct);
        return reading;
    }

    public Task<List<Reading>> GetAsync(string? sensorId, int page, int pageSize, CancellationToken ct = default)
        => _repo.GetAsync(sensorId, Math.Max(page, 1), Math.Clamp(pageSize, 1, 200), ct);

    public Task<List<Reading>> GetAlertsAsync(int limit, CancellationToken ct = default)
        => _repo.GetAlertsAsync(Math.Clamp(limit, 1, 200), ct);

    public async Task<List<SensorStatus>> GetSensorStatusAsync(CancellationToken ct = default)
    {
        var result = new List<SensorStatus>();
        foreach (var s in _catalog.All)
            result.Add(new SensorStatus(s, await _repo.GetLatestAsync(s.Id, ct)));
        return result;
    }

    public Task<int> ClearAsync(CancellationToken ct = default)
        => _repo.DeleteAllAsync(ct);
}

public class ReportService
{
    private const int MaxRows = 5000;
    private readonly IReadingRepository _repo;
    private readonly IReportGenerator _generator;

    public ReportService(IReadingRepository repo, IReportGenerator generator)
    {
        _repo = repo;
        _generator = generator;
    }

    public async Task<byte[]> BuildPdfAsync(string? sensorId = null, CancellationToken ct = default)
    {
        var rows = await _repo.GetForReportAsync(MaxRows, string.IsNullOrWhiteSpace(sensorId) ? null : sensorId, ct);
        return _generator.Generate(rows);
    }
}
