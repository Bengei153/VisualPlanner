// Infrastructure — projects straight off the DbContext, no aggregate, no Attachments loaded
using Microsoft.EntityFrameworkCore;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Infrastructure.Persistence;

public class ItemReadService : IItemReadService
{
    private readonly ApplicationDbContext _context;
    public ItemReadService(ApplicationDbContext context) => _context = context;

    public async Task<IReadOnlyList<ItemListDto>> GetProjectItemsAsync(Guid projectId, CancellationToken ct) =>
        await _context.Items.Where(i => i.ProjectId == projectId)
            .Select(i => new ItemListDto(i.Id, i.Type, i.Title, i.ParentId))
            .ToListAsync(ct);
}