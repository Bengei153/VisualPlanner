using Microsoft.EntityFrameworkCore;
using VisualPlanner.Domain.Aggregates.Projects;

namespace VisualPlanner.Infrastructure.Persistence.Repositories;

public class ProjectRepository : IProjectRepository
{
    private readonly ApplicationDbContext _context;
    public ProjectRepository(ApplicationDbContext context) => _context = context;

    public async Task<Project?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _context.Projects.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken ct = default) =>
        await _context.Projects.ToListAsync(ct);

    public void Add(Project project) => _context.Projects.Add(project);
}