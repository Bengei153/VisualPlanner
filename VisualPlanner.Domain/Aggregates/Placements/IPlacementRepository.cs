namespace VisualPlanner.Domain.Aggregates.Placements;

public interface IPlacementRepository
{
    Task<Placement?> GetByViewAndItemAsync(Guid viewId, Guid itemId, CancellationToken ct = default);
    Task<IReadOnlyList<Placement>> GetByViewIdAsync(Guid viewId, CancellationToken ct = default);
    Task<IReadOnlyList<Placement>> GetByItemIdAsync(Guid itemId, CancellationToken ct = default);
    void Add(Placement placement);
    void RemoveRange(IReadOnlyList<Placement> placements);
}