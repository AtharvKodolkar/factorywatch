namespace FactoryWatch.Domain;

public class Reading
{
    public int Id { get; set; }
    public string SensorId { get; set; } = "";
    public double Value { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public bool IsAlert { get; set; }
    public string? AlertMessage { get; set; }
}
