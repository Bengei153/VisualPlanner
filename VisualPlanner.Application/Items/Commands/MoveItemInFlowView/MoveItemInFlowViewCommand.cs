using MediatR;
using FluentValidation;
using VisualPlanner.Application.Common.Exceptions;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Domain.Aggregates.Items;
using VisualPlanner.Domain.Aggregates.Placements;
using VisualPlanner.Domain.Services;

namespace VisualPlanner.Application.Items.Commands.MoveItemInFlowView;

// FR-025 — the canvas client does the hit-test (was the drop inside another
// item's rendered bounds?); DroppedOnItemId = null means "empty canvas" = placement only.
public record MoveItemInFlowViewCommand(Guid ItemId, Guid ViewId, double X, double Y, Guid? DroppedOnItemId) : IRequest;

public class MoveItemInFlowViewCommandHandler : IRequestHandler<MoveItemInFlowViewCommand>
{
    private readonly IItemRepository _items;
    private readonly IPlacementRepository _placements;
    private readonly IItemHierarchyService _hierarchy;
    private readonly IUnitOfWork _unitOfWork;

    public MoveItemInFlowViewCommandHandler(
        IItemRepository items, IPlacementRepository placements,
        IItemHierarchyService hierarchy, IUnitOfWork unitOfWork)
    {
        _items = items; _placements = placements; _hierarchy = hierarchy; _unitOfWork = unitOfWork;
    }

    public async Task Handle(MoveItemInFlowViewCommand request, CancellationToken ct)
    {
        if (request.DroppedOnItemId is Guid targetParentId && targetParentId != request.ItemId)
        {
            var item = await _items.GetByIdAsync(request.ItemId, ct)
                ?? throw new NotFoundException(nameof(Item), request.ItemId);

            if (await _items.GetByIdAsync(targetParentId, ct) is null)
                throw new NotFoundException(nameof(Item), targetParentId);

            if (await _hierarchy.WouldCreateCycleAsync(request.ItemId, targetParentId, ct))
                throw new InvalidOperationException("That move would nest an item inside its own descendant.");

            item.Reparent(targetParentId);
        }

        var placement = await _placements.GetByViewAndItemAsync(request.ViewId, request.ItemId, ct);
        if (placement is null)
            _placements.Add(Placement.Create(request.ViewId, request.ItemId, request.X, request.Y));
        else
            placement.MoveTo(request.X, request.Y);

        await _unitOfWork.SaveChangesAsync(ct);
    }

}

public class MoveItemInFlowViewCommandValidator : AbstractValidator<MoveItemInFlowViewCommand>
{
    public MoveItemInFlowViewCommandValidator()
    {
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.ViewId).NotEmpty();
    }
}