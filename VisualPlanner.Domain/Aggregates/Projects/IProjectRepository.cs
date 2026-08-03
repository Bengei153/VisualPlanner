namespace VisualPlanner.Domain.Aggregates.Projects;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken ct = default); // project list/dashboard
    void Add(Project project);
}