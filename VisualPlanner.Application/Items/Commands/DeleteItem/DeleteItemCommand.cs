using MediatR;
using FluentValidation;
using VisualPlanner.Application.Common.Exceptions;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Domain.Aggregates.Connections;
using VisualPlanner.Domain.Aggregates.Items;
using VisualPlanner.Domain.Aggregates.Placements;

namespace VisualPlanner.Application.Items.Commands.DeleteItem;

public enum ItemDeletionStrategy { ReparentChildrenUp, CascadeDelete }

// FR-023
public record DeleteItemCommand(Guid ItemId, ItemDeletionStrategy Strategy) : IRequest;

public class DeleteItemCommandHandler : IRequestHandler<DeleteItemCommand>
{
    private readonly IItemRepository _items;
    private readonly IConnectionRepository _connections;
    private readonly IPlacementRepository _placements;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteItemCommandHandler(
        IItemRepository items, IConnectionRepository connections,
        IPlacementRepository placements, IUnitOfWork unitOfWork)
    {
        _items = items; _connections = connections; _placements = placements; _unitOfWork = unitOfWork;
    }

    public async Task Handle(DeleteItemCommand request, CancellationToken ct)
    {
        var item = await _items.GetByIdAsync(request.ItemId, ct)
            ?? throw new NotFoundException(nameof(Item), request.ItemId);

        if (request.Strategy == ItemDeletionStrategy.ReparentChildrenUp)
        {
            var directChildren = await _items.GetByParentIdAsync(item.Id, ct);
            foreach (var child in directChildren) child.Reparent(item.ParentId); // up to deleted item's own parent, or root
        }
        else
        {
            var descendantIds = await _items.GetDescendantIdsAsync(item.Id, ct);
            foreach (var id in descendantIds)
            {
                var descendant = await _items.GetByIdAsync(id, ct);
                if (descendant is not null) _items.Remove(descendant);
            }
        }

        foreach (var connection in await _connections.GetTouchingItemAsync(item.Id, ct))
            _connections.Remove(connection); // FR-023: removed either way

        _placements.RemoveRange(await _placements.GetByItemIdAsync(item.Id, ct)); // FR-023: removed either way

        _items.Remove(item); // attachments go with it — child entity (FR-003)

        await _unitOfWork.SaveChangesAsync(ct); // one transaction across all of the above
    }

}

public class DeleteItemCommandValidator : AbstractValidator<DeleteItemCommand>
{
    public DeleteItemCommandValidator() => RuleFor(x => x.ItemId).NotEmpty();
}