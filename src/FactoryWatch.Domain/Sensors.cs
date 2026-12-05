namespace FactoryWatch.Domain;

public record SensorDefinition(string Id, string Name, string Unit, double Min, double Max, double Nominal, double Noise);

public interface ISensorCatalog
{
    IReadOnlyList<SensorDefinition> All { get; }
    SensorDefinition? Find(string sensorId);
}

public class DefaultSensorCatalog : ISensorCatalog
{
    private readonly List<SensorDefinition> _sensors = new()
    {
        new("temp-1",      "Boiler Temperature", "\u00B0C",  10, 80, 45,  6),
        new("pressure-1",  "Line Pressure",      "bar",       1,  8, 4.5, 0.8),
        new("humidity-1",  "Room Humidity",      "%",        30, 70, 50,  5),
        new("vibration-1", "Motor Vibration",    "mm/s",      0,  7, 2.5, 1.2),
    };

    public IReadOnlyList<SensorDefinition> All => _sensors;

    public SensorDefinition? Find(string sensorId) =>
        _sensors.FirstOrDefault(s => string.Equals(s.Id, sensorId, StringComparison.OrdinalIgnoreCase));
}

public class SensorThresholdRule : IAlertRule
{
    private readonly ISensorCatalog _catalog;
    public SensorThresholdRule(ISensorCatalog catalog) => _catalog = catalog;

    public string Name => "SensorThreshold";

    public AlertResult? Evaluate(Reading r)
    {
        var s = _catalog.Find(r.SensorId);
        if (s is null) return null;
        if (r.Value >= s.Min && r.Value <= s.Max) return null;
        return new AlertResult(r.SensorId, $"{s.Name}: {r.Value} {s.Unit} outside {s.Min} to {s.Max} {s.Unit}");
    }
}
