namespace VisualPlanner.Domain.Services;
public record ItemDeletionImpact(IReadOnlyCollection<Guid> DirectChildIds, int AffectedConnectionCount);