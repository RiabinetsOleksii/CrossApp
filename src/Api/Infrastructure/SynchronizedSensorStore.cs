using Core.Abstractions;
using Core.Domain;
using Core.Storage;

namespace Api.Infrastructure;

// ISensorStore in the real CrossApp repo is synchronous, so adapt it safely
// for concurrent HTTP requests without changing labs 1-9 or inventing async APIs.
public sealed class SynchronizedSensorStore : ISensorStore, IAsyncSensorStore
{
    private readonly object _gate = new();
    private readonly InMemorySensorStore _inner = new();

    public IReadOnlyList<Sensor> List()
    {
        lock (_gate) return _inner.List();
    }

    public Sensor? GetById(string id)
    {
        lock (_gate) return _inner.GetById(id);
    }

    public void Add(Sensor item)
    {
        lock (_gate) _inner.Add(item);
    }

    public void Update(Sensor item)
    {
        lock (_gate) _inner.Update(item);
    }

    public bool Remove(string id)
    {
        lock (_gate) return _inner.Remove(id);
    }

    // In-memory work is synchronous and quick; do not fake I/O with Task.Run.
    // The async interface maintains CancellationToken support for HTTP/EF Core.
    public Task<IReadOnlyList<Sensor>> ListAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(List());
    }

    public Task<Sensor?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(GetById(id));
    }

    public Task AddAsync(Sensor item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        Add(item);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Sensor item, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        Update(item);
        return Task.CompletedTask;
    }

    public Task<bool> RemoveAsync(string id, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(Remove(id));
    }
}
