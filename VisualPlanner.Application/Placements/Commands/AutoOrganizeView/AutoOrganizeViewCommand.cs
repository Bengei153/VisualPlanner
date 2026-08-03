using MediatR;
using FluentValidation;
using VisualPlanner.Application.Common.Exceptions;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Domain.Aggregates.Connections;
using VisualPlanner.Domain.Aggregates.Placements;
using VisualPlanner.Domain.Aggregates.Views;
using VisualPlanner.Domain.Enums;

namespace VisualPlanner.Application.Placements.Commands.AutoOrganizeView;

public record PlacementSnapshot(Guid ItemId, double X, double Y);

// FR-016 — returns the pre-tidy snapshot so the client's undo stack can call
// UndoAutoOrganizeViewCommand with it; no server-side undo storage needed.
public record AutoOrganizeViewCommand(Guid ViewId) : IRequest<IReadOnlyList<PlacementSnapshot>>;

public class AutoOrganizeViewCommandHandler : IRequestHandler<AutoOrganizeViewCommand, IReadOnlyList<PlacementSnapshot>>
{
    private readonly IViewRepository _views;
    private readonly IPlacementRepository _placements;
    private readonly IConnectionRepository _connections;
    private readonly ILayoutEnginePort _layoutEngine;
    private readonly IUnitOfWork _unitOfWork;

    public AutoOrganizeViewCommandHandler(
        IViewRepository views, IPlacementRepository placements, IConnectionRepository connections,
        ILayoutEnginePort layoutEngine, IUnitOfWork unitOfWork)
    {
        _views = views; _placements = placements; _connections = connections;
        _layoutEngine = layoutEngine; _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PlacementSnapshot>> Handle(AutoOrganizeViewCommand request, CancellationToken ct)
    {
        var view = await _views.GetByIdAsync(request.ViewId, ct)
            ?? throw new NotFoundException(nameof(View), request.ViewId);

        if (view.LayoutMode != ViewLayoutMode.Freeform)
            throw new InvalidOperationException("Auto-organize only applies to freeform views."); // FR-016

        var current = await _placements.GetByViewIdAsync(request.ViewId, ct);
        var before = current.Select(p => new PlacementSnapshot(p.ItemId, p.X, p.Y)).ToList();
        var itemIds = current.Select(p => p.ItemId).ToHashSet();

        var allProjectConnections = await _connections.GetByProjectIdAsync(view.ProjectId, ct);
        var relevantConnections = allProjectConnections
            .Where(c => itemIds.Contains(c.SourceItemId) && itemIds.Contains(c.TargetItemId))
            .Select(c => (c.SourceItemId, c.TargetItemId))
            .ToList();

        var newPositions = _layoutEngine.ComputeLayout(itemIds.ToList(), relevantConnections);

        foreach (var placement in current)
            if (newPositions.TryGetValue(placement.ItemId, out var pos))
                placement.MoveTo(pos.X, pos.Y);

        await _unitOfWork.SaveChangesAsync(ct); // all placements move together = one atomic undo unit
        return before;
    }
}

public class AutoOrganizeViewCommandValidator : AbstractValidator<AutoOrganizeViewCommand>
{
    public AutoOrganizeViewCommandValidator() => RuleFor(x => x.ViewId).NotEmpty();
}