using MediatR;
using VisualPlanner.Domain.Aggregates.Items;
using VisualPlanner.Domain.Aggregates.Connections;
using VisualPlanner.Domain.Aggregates.Placements;
using VisualPlanner.Domain.Aggregates.Views;

namespace VisualPlanner.Application.Views.Queries.GetFlowViewData;

public record GetFlowViewDataQuery(Guid ProjectId) : IRequest<FlowViewDataDto>;

public record ItemNodeDto(Guid Id, string Type, string Title, Guid? ParentId);
public record ConnectionEdgeDto(Guid Id, Guid SourceItemId, Guid TargetItemId, string Direction, string? Label);
public record PlacementDto(Guid ItemId, double X, double Y);
public record FlowViewDataDto(Guid ViewId, IReadOnlyList<ItemNodeDto> Items, IReadOnlyList<ConnectionEdgeDto> Connections, IReadOnlyList<PlacementDto> Placements);

public class GetFlowViewDataQueryHandler : IRequestHandler<GetFlowViewDataQuery, FlowViewDataDto>
{
    private readonly IViewRepository _views;
    private readonly IItemRepository _items;
    private readonly IConnectionRepository _connections;
    private readonly IPlacementRepository _placements;

    public GetFlowViewDataQueryHandler(IViewRepository views, IItemRepository items, IConnectionRepository connections, IPlacementRepository placements)
    {
        _views = views; _items = items; _connections = connections; _placements = placements;
    }

    public async Task<FlowViewDataDto> Handle(GetFlowViewDataQuery request, CancellationToken ct)
    {
        var views = await _views.GetByProjectIdAsync(request.ProjectId, ct);
        var flowView = views.First(v => v.Type == Domain.Enums.ViewType.Flow); // seeded by CreateProjectCommand

        var items = await _items.GetByProjectIdAsync(request.ProjectId, ct);
        var connections = await _connections.GetByProjectIdAsync(request.ProjectId, ct);
        var placements = await _placements.GetByViewIdAsync(flowView.Id, ct);

        return new FlowViewDataDto(
            flowView.Id,
            items.Select(i => new ItemNodeDto(i.Id, i.Type, i.Title, i.ParentId)).ToList(),
            connections.Select(c => new ConnectionEdgeDto(c.Id, c.SourceItemId, c.TargetItemId, c.Direction.ToString(), c.Label)).ToList(),
            placements.Select(p => new PlacementDto(p.ItemId, p.X, p.Y)).ToList());
    }
}