using VisualPlanner.Domain.Aggregates.Items;

namespace VisualPlanner.Domain.Services;

// FR-022 — cycle prevention needs visibility across every Item in the project.
public interface IItemHierarchyService
{
    Task<bool> WouldCreateCycleAsync(Guid itemId, Guid? proposedParentId, CancellationToken ct = default);
}

public class ItemHierarchyService : IItemHierarchyService
{
    private readonly IItemRepository _items;
    public ItemHierarchyService(IItemRepository items) => _items = items;

    // FR-022 — a cycle exists if the proposed new parent is already a
    // descendant of the item being moved.
    public async Task<bool> WouldCreateCycleAsync(Guid itemId, Guid? proposedParentId, CancellationToken ct = default)
    {
        if (proposedParentId is null) return false;
        if (proposedParentId == itemId) return true;
        var descendantIds = await _items.GetDescendantIdsAsync(itemId, ct);
        return descendantIds.Contains(proposedParentId.Value);
    }
}
