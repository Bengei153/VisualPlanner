namespace VisualPlanner.Domain.Aggregates.Views;

public interface IViewRepository
{
    Task<View?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<View>> GetByProjectIdAsync(Guid projectId, CancellationToken ct = default);
    void Add(View view);
}