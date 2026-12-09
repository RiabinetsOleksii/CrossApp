namespace Infrastructure.Persistence;

// Persistence-only child table demonstrating the required 1:N relationship.
// API CRUD of Lab10 remains unchanged; readings may be added by a later feature.
public sealed class SensorReadingRow
{
    public long Id { get; set; }
    public string SensorId { get; set; } = string.Empty;
    public double Value { get; set; }
    public string Unit { get; set; } = string.Empty;
    public DateTimeOffset CapturedAtUtc { get; set; }

    public SensorRow Sensor { get; set; } = null!;
}
