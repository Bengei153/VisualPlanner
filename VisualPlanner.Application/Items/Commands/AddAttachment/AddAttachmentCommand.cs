using MediatR;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using VisualPlanner.Application.Common.Exceptions;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Application.Items.Commands.ProcessAttachment;
using VisualPlanner.Domain.Aggregates.Items;
using VisualPlanner.Domain.Enums;

namespace VisualPlanner.Application.Items.Commands.AddAttachment;

public record AddAttachmentCommand(Guid ItemId, AttachmentKind Kind, Stream FileContent, string FileExtension, long SizeBytes, string? ContentType) : IRequest<Guid>;

public class AddAttachmentCommandHandler : IRequestHandler<AddAttachmentCommand, Guid>
{
    private readonly IItemRepository _items;
    private readonly IFileStorage _storage;
    private readonly IBackgroundTaskQueue _queue;
    private readonly IUnitOfWork _unitOfWork;

    public AddAttachmentCommandHandler(IItemRepository items, IFileStorage storage, IBackgroundTaskQueue queue, IUnitOfWork unitOfWork)
    {
        _items = items; _storage = storage; _queue = queue; _unitOfWork = unitOfWork;
    }

    public async Task<Guid> Handle(AddAttachmentCommand request, CancellationToken ct)
    {
        var item = await _items.GetByIdAsync(request.ItemId, ct) ?? throw new NotFoundException(nameof(Item), request.ItemId);

        var storageRef = await _storage.SaveAsync(request.FileContent, request.FileExtension, ct);
        var attachment = item.AddAttachment(request.Kind, storageRef, request.SizeBytes, request.ContentType);
        await _unitOfWork.SaveChangesAsync(ct);

        if (request.Kind is AttachmentKind.Voice or AttachmentKind.Pdf) // images need no processing
        {
            var itemId = request.ItemId; var attachmentId = attachment.Id; var kind = request.Kind;
            _queue.QueueBackgroundWorkItem(async (services, workCt) =>
            {
                using var scope = services.CreateScope(); // background work runs outside the request's DI scope
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Send(new ProcessAttachmentCommand(itemId, attachmentId, kind), workCt);
            });
        }
        return attachment.Id;
    }
}

public class AddAttachmentCommandValidator : AbstractValidator<AddAttachmentCommand>
{
    public AddAttachmentCommandValidator()
    {
        RuleFor(x => x.ItemId).NotEmpty();
        // NFR-008 — 25MB for images/PDFs, reused as a size proxy for voice too:
        // true 10-minute duration checking needs audio decoding, out of scope for v1.
        RuleFor(x => x.SizeBytes).LessThanOrEqualTo(25 * 1024 * 1024).WithMessage("File exceeds the 25MB limit.");
    }
}