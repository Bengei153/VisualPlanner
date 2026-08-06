using FluentValidation;
using MediatR;
using VisualPlanner.Application.Common.Exceptions;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Domain.Aggregates.Items;

namespace VisualPlanner.Application.Items.Commands.CreateItem;

public record CreateItemCommand(Guid ProjectId, string Type, string Title, string Body, Guid? ParentId) : IRequest<Guid>;

public class CreateItemCommandHandler : IRequestHandler<CreateItemCommand, Guid>
{
    private readonly IItemRepository _items;
    private readonly IUnitOfWork _unitOfWork;
    public CreateItemCommandHandler(IItemRepository items, IUnitOfWork unitOfWork) { _items = items; _unitOfWork = unitOfWork; }

    public async Task<Guid> Handle(CreateItemCommand request, CancellationToken ct)
    {
        if (request.ParentId is not null && await _items.GetByIdAsync(request.ParentId.Value, ct) is null)
            throw new NotFoundException(nameof(Item), request.ParentId.Value);

        var item = Item.Create(request.ProjectId, request.Type, request.Title, request.Body, request.ParentId);
        _items.Add(item);
        await _unitOfWork.SaveChangesAsync(ct);
        return item.Id;
    }
}

public class CreateItemCommandValidator : AbstractValidator<CreateItemCommand>
{
    public CreateItemCommandValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Type).NotEmpty().MaximumLength(100);
    }
}