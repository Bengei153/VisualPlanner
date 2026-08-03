using VisualPlanner.Domain.Aggregates.Connections;
using VisualPlanner.Domain.Aggregates.Items;

namespace VisualPlanner.Domain.Services;

// FR-023 — computes what a deletion touches, so the Application handler can
// show the confirmation, then execute the user's choice in one transaction.
public interface IItemDeletionPlanner
{
    Task<ItemDeletionImpact> PlanAsync(Guid itemId, CancellationToken ct = default);
}

public class ItemDeletionPlanner : IItemDeletionPlanner
{
    private readonly IItemRepository _items;
    private readonly IConnectionRepository _connections;

    public ItemDeletionPlanner(IItemRepository items, IConnectionRepository connections)
    {
        _items = items; _connections = connections;
    }

    public async Task<ItemDeletionImpact> PlanAsync(Guid itemId, CancellationToken ct = default)
    {
        var directChildren = await _items.GetByParentIdAsync(itemId, ct);
        var touching = await _connections.GetTouchingItemAsync(itemId, ct);
        return new ItemDeletionImpact(directChildren.Select(c => c.Id).ToList(), touching.Count);
    }
}