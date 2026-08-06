using MediatR;
using FluentValidation;
using VisualPlanner.Application.Common.Exceptions;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Domain.Aggregates.Items;
using VisualPlanner.Domain.Services;

namespace VisualPlanner.Application.Items.Commands.ReparentItem;

// FR-005 / FR-011 / FR-022
public record ReparentItemCommand(Guid ItemId, Guid? NewParentId) : IRequest;

public class ReparentItemCommandHandler : IRequestHandler<ReparentItemCommand>
{
    private readonly IItemRepository _items;
    private readonly IItemHierarchyService _hierarchy;
    private readonly IUnitOfWork _unitOfWork;

    public ReparentItemCommandHandler(IItemRepository items, IItemHierarchyService hierarchy, IUnitOfWork unitOfWork)
    {
        _items = items; _hierarchy = hierarchy; _unitOfWork = unitOfWork;
    }

    public async Task Handle(ReparentItemCommand request, CancellationToken ct)
    {
        var item = await _items.GetByIdAsync(request.ItemId, ct)
            ?? throw new NotFoundException(nameof(Item), request.ItemId);

        if (request.NewParentId is not null)
        {
            var parentExists = await _items.GetByIdAsync(request.NewParentId.Value, ct) is not null;
            if (!parentExists) throw new NotFoundException(nameof(Item), request.NewParentId.Value);
        }

        if (request.NewParentId is not null &&
            await _hierarchy.WouldCreateCycleAsync(request.ItemId, request.NewParentId, ct))
            throw new InvalidOperationException("That move would nest an item inside its own descendant.");

        item.Reparent(request.NewParentId); // FR-007: connections untouched, by construction
        await _unitOfWork.SaveChangesAsync(ct);
    }

}

public class ReparentItemCommandValidator : AbstractValidator<ReparentItemCommand>
{
    public ReparentItemCommandValidator() => RuleFor(x => x.ItemId).NotEmpty();
}