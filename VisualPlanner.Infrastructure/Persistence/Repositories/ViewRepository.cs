using Microsoft.EntityFrameworkCore;
using VisualPlanner.Domain.Aggregates.Views;

namespace VisualPlanner.Infrastructure.Persistence.Repositories;

public class ViewRepository : IViewRepository
{
    private readonly ApplicationDbContext _context;
    public ViewRepository(ApplicationDbContext context) => _context = context;

    public async Task<View?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _context.Views.FirstOrDefaultAsync(v => v.Id == id, ct);

    public async Task<IReadOnlyList<View>> GetByProjectIdAsync(Guid projectId, CancellationToken ct = default) =>
        await _context.Views.Where(v => v.ProjectId == projectId).ToListAsync(ct);

    public void Add(View view) => _context.Views.Add(view);
}