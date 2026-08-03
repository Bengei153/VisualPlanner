using MediatR;
using VisualPlanner.Domain.Services;

namespace VisualPlanner.Application.Items.Queries.GetItemDeletionImpact;

public record GetItemDeletionImpactQuery(Guid ItemId) : IRequest<ItemDeletionImpactDto>;
public record ItemDeletionImpactDto(int ChildCount, int AffectedConnectionCount);

public class GetItemDeletionImpactQueryHandler : IRequestHandler<GetItemDeletionImpactQuery, ItemDeletionImpactDto>
{
    private readonly IItemDeletionPlanner _planner;
    public GetItemDeletionImpactQueryHandler(IItemDeletionPlanner planner) => _planner = planner;

    public async Task<ItemDeletionImpactDto> Handle(GetItemDeletionImpactQuery request, CancellationToken ct)
    {
        var impact = await _planner.PlanAsync(request.ItemId, ct);
        return new ItemDeletionImpactDto(impact.DirectChildIds.Count, impact.AffectedConnectionCount);
    }
}