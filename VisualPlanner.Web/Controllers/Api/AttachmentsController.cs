using Microsoft.AspNetCore.Mvc;
using MediatR;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Application.Items.Commands.AddAttachment;
using VisualPlanner.Application.Items.Queries.GetItemAttachments;
using VisualPlanner.Domain.Aggregates.Items;
using VisualPlanner.Domain.Enums;

namespace VisualPlanner.Web.Controllers.Api;

[ApiController]
[Route("api/items/{itemId:guid}/attachments")]
public class AttachmentsController : ControllerBase
{
    private readonly IMediator _mediator;
    public AttachmentsController(IMediator mediator) => _mediator = mediator;

    public record AttachmentDto(Guid Id, Guid ItemId, string Kind, string? Transcript, string? ExtractedText, long? SizeBytes, string? ContentType);

    [HttpPost]
    [RequestSizeLimit(30_000_000)] // slightly above NFR-008's 25MB so the validator's message is what the user sees, not a raw framework rejection
    public async Task<IActionResult> Upload(Guid itemId, IFormFile file, [FromForm] AttachmentKind kind, CancellationToken ct)
    {
        if (file.Length == 0) return BadRequest(new { error = "Empty file." });
        await using var stream = file.OpenReadStream();
        var extension = Path.GetExtension(file.FileName);
        var attachmentId = await _mediator.Send(new AddAttachmentCommand(itemId, kind, stream, extension, file.Length, file.ContentType), ct);
        return Ok(new { id = attachmentId });
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid itemId, CancellationToken ct) =>
        Ok(await _mediator.Send(new GetItemAttachmentsQuery(itemId), ct));

    // Pragmatic exception to normal command/query routing — this is byte
    // streaming, not business logic, so going straight to the repository/storage here.
    [HttpGet("{attachmentId:guid}/file")]
    public async Task<IActionResult> Download(Guid itemId, Guid attachmentId,
        [FromServices] IItemRepository items, [FromServices] IFileStorage storage, CancellationToken ct)
    {
        var item = await items.GetByIdAsync(itemId, ct);
        var attachment = item?.Attachments.FirstOrDefault(a => a.Id == attachmentId);
        if (attachment is null) return NotFound();
        var stream = await storage.OpenReadAsync(attachment.StorageRef, ct);
        return File(stream, attachment.ContentType ?? "application/octet-stream");
    }
}