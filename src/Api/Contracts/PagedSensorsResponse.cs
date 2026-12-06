namespace Api.Contracts;

public sealed record PagedSensorsResponse(
    IReadOnlyList<SensorDto> Items,
    int Total);
