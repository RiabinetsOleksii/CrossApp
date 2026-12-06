using Api.Contracts;
using Api.Filters;
using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using SensorDto = Api.Contracts.SensorDto;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class SensorEndpoints
{
    public static void MapSensorEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/sensors").WithTags("Sensors");

        group.MapGet("", ListSensors).WithName("ListSensors");
        group.MapGet("/{id}", GetSensor).WithName("GetSensor");

        group.MapPost("", CreateSensor)
            .WithName("CreateSensor")
            .AddEndpointFilter<SensorValidationFilter>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", UpdateSensor)
            .WithName("UpdateSensor")
            .AddEndpointFilter<SensorValidationFilter>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}", DeleteSensor).WithName("DeleteSensor");
    }

    // Optional task #1: page/pageSize/search; GET never mutates the store.
    private static async Task<Results<Ok<PagedSensorsResponse>, ValidationProblem>> ListSensors(
        IAsyncSensorStore store,
        int page = 1,
        int pageSize = 20,
        string? search = null,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var errors = new Dictionary<string, string[]>();
        if (page < 1) errors[nameof(page)] = ["РЎС‚РѕСЂС–РЅРєР° РјР°С” Р±СѓС‚Рё >= 1."];
        if (pageSize is < 1 or > 100)
            errors[nameof(pageSize)] = ["Р РѕР·РјС–СЂ СЃС‚РѕСЂС–РЅРєРё РјР°С” Р±СѓС‚Рё РІС–Рґ 1 РґРѕ 100."];
        if (search?.Length > 200)
            errors[nameof(search)] = ["РџРѕС€СѓРє: РјР°РєСЃРёРјСѓРј 200 СЃРёРјРІРѕР»С–РІ."];
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        IEnumerable<Sensor> sensors = await store.ListAsync(ct);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            sensors = sensors.Where(s =>
                s.Id.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.ControllerId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.Model.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (s.Location?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var ordered = sensors.OrderBy(s => s.Id, StringComparer.OrdinalIgnoreCase).ToList();
        var total = ordered.Count;
        var skip = (long)(page - 1) * pageSize;
        var items = skip >= total
            ? new List<SensorDto>()
            : ordered.Skip((int)skip).Take(pageSize).Select(SensorDto.FromDomain).ToList();

        return TypedResults.Ok(new PagedSensorsResponse(items, total));
    }

    private static async Task<Results<Ok<SensorDto>, NotFound>> GetSensor(
        string id, IAsyncSensorStore store, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var sensor = await store.GetByIdAsync(id, ct);
        return sensor is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(SensorDto.FromDomain(sensor));
    }

    private static async Task<Created<SensorDto>> CreateSensor(
        SaveSensorRequest request, IAsyncSensorStore store, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var id = $"S-{Guid.NewGuid().ToString("N")[..8]}";
        var sensor = BuildSensor(id, request);
        await store.AddAsync(sensor, ct);
        return TypedResults.Created($"/api/sensors/{sensor.Id}", SensorDto.FromDomain(sensor));
    }

    private static async Task<Results<Ok<SensorDto>, NotFound>> UpdateSensor(
        string id, SaveSensorRequest request, IAsyncSensorStore store, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var existing = await store.GetByIdAsync(id, ct);
        if (existing is null) return TypedResults.NotFound();

        // Keep Core's legal status-transition graph when replacing fields with PUT.
        EnsureValidTransition(existing.Status, request.Status, id);
        var replacement = BuildSensor(existing.Id, request);
        await store.UpdateAsync(replacement, ct);
        return TypedResults.Ok(SensorDto.FromDomain(replacement));
    }

    private static async Task<Results<NoContent, NotFound>> DeleteSensor(
        string id, IAsyncSensorStore store, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return await store.RemoveAsync(id, ct) ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    private static Sensor BuildSensor(string id, SaveSensorRequest request) =>
        Sensor.FromStorageDto(new SensorStorageDto(
            id,
            request.ControllerId!,
            request.Model!,
            request.PingIntervalMs,
            request.Location,
            request.Status));

    private static void EnsureValidTransition(
        SensorStatus previous, SensorStatus next, string id)
    {
        if (previous == next) return;

        var valid = (previous, next) switch
        {
            (SensorStatus.New, SensorStatus.Active) => true,
            (SensorStatus.Active, SensorStatus.Maintenance) => true,
            (SensorStatus.Active, SensorStatus.Broken) => true,
            (SensorStatus.Maintenance, SensorStatus.Active) => true,
            (SensorStatus.Maintenance, SensorStatus.Broken) => true,
            _ => false
        };
        if (!valid)
            throw new DomainException($"РЎРµРЅСЃРѕСЂ {id}: РїРµСЂРµС…С–Рґ {previous} -> {next} РЅРµРјРѕР¶Р»РёРІРёР№.");
    }
}

