using Microsoft.EntityFrameworkCore;
using VisualPlanner.Domain.Aggregates.Placements;

namespace VisualPlanner.Infrastructure.Persistence.Repositories;

public class PlacementRepository : IPlacementRepository
{
    private readonly ApplicationDbContext _context;
    public PlacementRepository(ApplicationDbContext context) => _context = context;

    public async Task<Placement?> GetByViewAndItemAsync(Guid viewId, Guid itemId, CancellationToken ct = default) =>
        await _context.Placements.FirstOrDefaultAsync(p => p.ViewId == viewId && p.ItemId == itemId, ct);

    public async Task<IReadOnlyList<Placement>> GetByViewIdAsync(Guid viewId, CancellationToken ct = default) =>
        await _context.Placements.Where(p => p.ViewId == viewId).ToListAsync(ct);

    public async Task<IReadOnlyList<Placement>> GetByItemIdAsync(Guid itemId, CancellationToken ct = default) =>
        await _context.Placements.Where(p => p.ItemId == itemId).ToListAsync(ct);

    public void Add(Placement placement) => _context.Placements.Add(placement);

    // IReadOnlyList<T> satisfies IEnumerable<T>, so this passes straight through to EF's RemoveRange.
    public void RemoveRange(IReadOnlyList<Placement> placements) => _context.Placements.RemoveRange(placements);
}