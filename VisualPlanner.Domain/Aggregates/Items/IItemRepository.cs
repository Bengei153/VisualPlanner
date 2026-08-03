namespace VisualPlanner.Domain.Aggregates.Items;

public interface IItemRepository
{
    Task<Item?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Item>> GetByProjectIdAsync(Guid projectId, CancellationToken ct = default);
    Task<IReadOnlyList<Item>> GetByParentIdAsync(Guid parentId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> GetDescendantIdsAsync(Guid itemId, CancellationToken ct = default);
    void Add(Item item);
    void Remove(Item item);
}