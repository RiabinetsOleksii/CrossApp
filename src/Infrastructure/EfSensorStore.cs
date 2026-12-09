using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// Scoped EF Core store. Both old sync ISensorStore and Lab10 async IAsyncSensorStore
// remain available; there is no EF dependency in the domain project.
public sealed class EfSensorStore(AppDbContext db) : ISensorStore, IAsyncSensorStore
{
    private static Sensor ToDomain(SensorRow row) => Sensor.FromStorageDto(new SensorStorageDto(
        row.Id, row.ControllerId, row.Model, row.PingIntervalMs, row.Location, row.Status));

    private static SensorRow ToRow(Sensor sensor)
    {
        var dto = sensor.ToStorageDto();
        return new SensorRow
        {
            Id = dto.Id,
            ControllerId = dto.ControllerId,
            Model = dto.Model,
            PingIntervalMs = dto.PingIntervalMs,
            Location = dto.Location,
            Status = dto.Status
        };
    }

    private static void Apply(SensorRow row, Sensor sensor)
    {
        var dto = sensor.ToStorageDto();
        row.ControllerId = dto.ControllerId;
        row.Model = dto.Model;
        row.PingIntervalMs = dto.PingIntervalMs;
        row.Location = dto.Location;
        row.Status = dto.Status;
    }

    public IReadOnlyList<Sensor> List() => db.Sensors.AsNoTracking()
        .OrderBy(x => x.Id).AsEnumerable().Select(ToDomain).ToList();

    public Sensor? GetById(string id) => db.Sensors.AsNoTracking()
        .SingleOrDefault(x => x.Id == id) is { } row ? ToDomain(row) : null;

    public void Add(Sensor item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (db.Sensors.Any(x => x.Id == item.Id))
            throw new DomainException($"Сенсор {item.Id} уже існує.");
        db.Sensors.Add(ToRow(item));
        db.SaveChanges();
    }

    public void Update(Sensor item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var row = db.Sensors.SingleOrDefault(x => x.Id == item.Id)
            ?? throw new DomainException($"Сенсор {item.Id} не знайдено для оновлення.");
        Apply(row, item);
        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        var row = db.Sensors.SingleOrDefault(x => x.Id == id);
        if (row is null) return false;
        db.Sensors.Remove(row);
        db.SaveChanges();
        return true;
    }

    public async Task<IReadOnlyList<Sensor>> ListAsync(CancellationToken ct = default)
    {
        var rows = await db.Sensors.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct);
        return rows.Select(ToDomain).ToList();
    }

    public async Task<Sensor?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var row = await db.Sensors.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        return row is null ? null : ToDomain(row);
    }

    public async Task AddAsync(Sensor item, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (await db.Sensors.AnyAsync(x => x.Id == item.Id, ct))
            throw new DomainException($"Сенсор {item.Id} уже існує.");
        await db.Sensors.AddAsync(ToRow(item), ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Sensor item, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(item);
        var row = await db.Sensors.SingleOrDefaultAsync(x => x.Id == item.Id, ct)
            ?? throw new DomainException($"Сенсор {item.Id} не знайдено для оновлення.");
        Apply(row, item);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> RemoveAsync(string id, CancellationToken ct = default)
    {
        var row = await db.Sensors.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (row is null) return false;
        db.Sensors.Remove(row);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
