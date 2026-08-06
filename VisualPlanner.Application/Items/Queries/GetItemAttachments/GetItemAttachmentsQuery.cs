using MediatR;
using VisualPlanner.Domain.Aggregates.Items;

namespace VisualPlanner.Application.Items.Queries.GetItemAttachments;

public record GetItemAttachmentsQuery(Guid ItemId) : IRequest<IReadOnlyList<AttachmentDto>>;
public record AttachmentDto(Guid Id, string Kind, string? Transcript, string? ExtractedText, long? SizeBytes, string? ContentType);

public class GetItemAttachmentsQueryHandler : IRequestHandler<GetItemAttachmentsQuery, IReadOnlyList<AttachmentDto>>
{
    private readonly IItemRepository _items;
    public GetItemAttachmentsQueryHandler(IItemRepository items) => _items = items;

    public async Task<IReadOnlyList<AttachmentDto>> Handle(GetItemAttachmentsQuery request, CancellationToken ct)
    {
        var item = await _items.GetByIdAsync(request.ItemId, ct);
        return item?.Attachments.Select(a => new AttachmentDto(a.Id, a.Kind.ToString(), a.Transcript, a.ExtractedText, a.SizeBytes, a.ContentType)).ToList()
            ?? new List<AttachmentDto>();
    }
}