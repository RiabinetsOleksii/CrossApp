using Core.Domain;

namespace Api.Contracts;

// HTTP representation is intentionally independent of the Core storage DTO.
public sealed record SensorDto(
    string Id,
    string ControllerId,
    string Model,
    int PingIntervalMs,
    string? Location,
    SensorStatus Status)
{
    public static SensorDto FromDomain(Sensor sensor) => new(
        sensor.Id,
        sensor.ControllerId,
        sensor.Model,
        sensor.PingIntervalMs,
        sensor.Location,
        sensor.Status);
}
