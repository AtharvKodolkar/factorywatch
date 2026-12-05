namespace FactoryWatch.Domain;

public record AlertResult(string SensorId, string Message);

public interface IAlertRule
{
    string Name { get; }
    AlertResult? Evaluate(Reading reading);
}

public class ThresholdRule : IAlertRule
{
    private readonly double _min, _max;
    public ThresholdRule(double min, double max) => (_min, _max) = (min, max);

    public string Name => "Threshold";

    public AlertResult? Evaluate(Reading r) =>
        r.Value < _min || r.Value > _max
            ? new AlertResult(r.SensorId, $"Value {r.Value} outside [{_min}, {_max}]")
            : null;
}
