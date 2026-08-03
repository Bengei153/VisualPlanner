using Microsoft.EntityFrameworkCore;
using VisualPlanner.Domain.Aggregates.Connections;
using VisualPlanner.Infrastructure.Persistence;

public class ConnectionRepository : IConnectionRepository
{
    private readonly ApplicationDbContext _context;
    public ConnectionRepository(ApplicationDbContext context) => _context = context;

    public async Task<Connection?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _context.Connections.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<Connection>> GetByProjectIdAsync(Guid projectId, CancellationToken ct = default) =>
        await _context.Connections.Where(c => c.ProjectId == projectId).ToListAsync(ct);

    public async Task<IReadOnlyList<Connection>> GetTouchingItemAsync(Guid itemId, CancellationToken ct = default) =>
        await _context.Connections.Where(c => c.SourceItemId == itemId || c.TargetItemId == itemId).ToListAsync(ct);

    public void Add(Connection connection) => _context.Connections.Add(connection);
    public void Remove(Connection connection) => _context.Connections.Remove(connection);
}