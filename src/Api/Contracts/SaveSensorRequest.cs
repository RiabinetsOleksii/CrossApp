using Core.Domain;

namespace Api.Contracts;

// User input is validated in SaveSensorRequestValidator / SensorValidationFilter.
// id is not accepted from the client for POST; PUT takes it from the URL.
public sealed record SaveSensorRequest(
    string? ControllerId,
    string? Model,
    int PingIntervalMs,
    string? Location = null,
    SensorStatus Status = SensorStatus.New);
