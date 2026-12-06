using Core.Domain;

namespace Core.Abstractions;

/// <summary>
/// Additive async boundary for Lab10/11. The original ISensorStore remains
/// unchanged for labs 1-9; an in-memory adapter can return completed tasks.
/// </summary>
public interface IAsyncSensorStore
{
    Task<IReadOnlyList<Sensor>> ListAsync(CancellationToken ct = default);
    Task<Sensor?> GetByIdAsync(string id, CancellationToken ct = default);
    Task AddAsync(Sensor item, CancellationToken ct = default);
    Task UpdateAsync(Sensor item, CancellationToken ct = default);
    Task<bool> RemoveAsync(string id, CancellationToken ct = default);
}
