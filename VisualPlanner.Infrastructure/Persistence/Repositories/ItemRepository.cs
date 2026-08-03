using Microsoft.EntityFrameworkCore;
using VisualPlanner.Domain.Aggregates.Items;
using VisualPlanner.Infrastructure.Persistence;

namespace VisualPlanner.Infrastructure.Persistence.Repositories;

public class ItemRepository : IItemRepository
{
    private readonly ApplicationDbContext _context;
    public ItemRepository(ApplicationDbContext context) => _context = context;

    public async Task<Item?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _context.Items.Include(i => i.Attachments).FirstOrDefaultAsync(i => i.Id == id, ct);

    public async Task<IReadOnlyList<Item>> GetByProjectIdAsync(Guid projectId, CancellationToken ct = default) =>
        await _context.Items.Where(i => i.ProjectId == projectId).ToListAsync(ct);

    public async Task<IReadOnlyList<Item>> GetByParentIdAsync(Guid parentId, CancellationToken ct = default) =>
        await _context.Items.Where(i => i.ParentId == parentId).ToListAsync(ct);

    // Recursive CTE, not an in-memory tree walk — this is the whole reason
    // Item is its own aggregate rather than a collection inside Project.
    // FR-022 and FR-023 call this on every reparent and delete.
    public async Task<IReadOnlyList<Guid>> GetDescendantIdsAsync(Guid itemId, CancellationToken ct = default)
    {
        const string sql = """
            WITH RECURSIVE descendants AS (
                SELECT "Id" FROM "Items" WHERE "ParentId" = {0}
                UNION ALL
                SELECT i."Id" FROM "Items" i INNER JOIN descendants d ON i."ParentId" = d."Id"
            )
            SELECT "Id" FROM descendants
            """;
        return await _context.Database.SqlQueryRaw<Guid>(sql, itemId).ToListAsync(ct);
    }

    public void Add(Item item) => _context.Items.Add(item);
    public void Remove(Item item) => _context.Items.Remove(item);

    
}