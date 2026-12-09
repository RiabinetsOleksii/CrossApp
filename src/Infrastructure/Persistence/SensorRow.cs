using Core.Domain;

namespace Infrastructure.Persistence;

// EF persistence row, deliberately separate from Core.Domain.Sensor.
public sealed class SensorRow
{
    public string Id { get; set; } = string.Empty;
    public string ControllerId { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int PingIntervalMs { get; set; }
    public string? Location { get; set; }
    public SensorStatus Status { get; set; }

    // One sensor can have many measurement readings (1:N).
    public List<SensorReadingRow> Readings { get; set; } = [];
}
