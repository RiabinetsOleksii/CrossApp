namespace CrossApp.Contracts;

// Wire contracts only. Neither EF nor the Core domain is referenced here.
public enum SensorState { New = 0, Active = 1, Maintenance = 2, Broken = 3 }
public sealed record SensorDto(string Id, string ControllerId, string Model, int PingIntervalMs,
    string? Location, SensorState Status);
public sealed record SaveSensorRequest(string? ControllerId, string? Model, int PingIntervalMs,
    string? Location = null, SensorState Status = SensorState.New);
public sealed record PagedSensorsResponse(IReadOnlyList<SensorDto> Items, int Total);
public sealed record ApiProblem(string? Title, string? Detail, Dictionary<string, string[]>? Errors);
