using MediatR;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Domain.Aggregates.Items;
using VisualPlanner.Domain.Enums;

namespace VisualPlanner.Application.Items.Commands.ProcessAttachment;

public record ProcessAttachmentCommand(Guid ItemId, Guid AttachmentId, AttachmentKind Kind) : IRequest;

public class ProcessAttachmentCommandHandler : IRequestHandler<ProcessAttachmentCommand>
{
    private readonly IItemRepository _items;
    private readonly ITranscriptionPort _transcription;
    private readonly IPdfTextExtractionPort _pdfExtraction;
    private readonly IUnitOfWork _unitOfWork;

    public ProcessAttachmentCommandHandler(IItemRepository items, ITranscriptionPort transcription,
        IPdfTextExtractionPort pdfExtraction, IUnitOfWork unitOfWork)
    {
        _items = items; _transcription = transcription; _pdfExtraction = pdfExtraction; _unitOfWork = unitOfWork;
    }

    public async Task Handle(ProcessAttachmentCommand request, CancellationToken ct)
    {
        var item = await _items.GetByIdAsync(request.ItemId, ct);
        var attachment = item?.Attachments.FirstOrDefault(a => a.Id == request.AttachmentId);
        if (item is null || attachment is null) return; // deleted before processing ran — nothing to do

        if (request.Kind == AttachmentKind.Voice)
            attachment.ApplyTranscript(await _transcription.TranscribeAsync(attachment.StorageRef, ct));
        else if (request.Kind == AttachmentKind.Pdf)
            attachment.ApplyExtractedText(await _pdfExtraction.ExtractTextAsync(attachment.StorageRef, ct));

        await _unitOfWork.SaveChangesAsync(ct);
    }
}