using VisualPlanner.Domain.Common;
using VisualPlanner.Domain.Enums;

namespace VisualPlanner.Domain.Aggregates.Items;

// Metadata only — file bytes live in blob storage via StorageRef, so loading
// an Item never pulls attachment content into memory (NFR-004).
public class Attachment : Entity
{
    public Guid ItemId { get; private set; }
    public AttachmentKind Kind { get; private set; }
    public string StorageRef { get; private set; } = null!;
    public string? Transcript { get; private set; }      // FR-018, populated async
    public string? ExtractedText { get; private set; }   // FR-019, populated async
    public string? ContentType { get; private set; }
    public long? SizeBytes { get; private set; }
    public int? DurationSeconds { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Attachment() { }

    private Attachment(Guid id, Guid itemId, AttachmentKind kind, string storageRef) : base(id)
    {
        ItemId = itemId;
        Kind = kind;
        StorageRef = storageRef;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static Attachment Create(Guid itemId, AttachmentKind kind, string storageRef) =>
        new(Guid.NewGuid(), itemId, kind, storageRef);

    // Called by an Infrastructure background job once processing finishes (FR-018/FR-019).
    public void ApplyTranscript(string transcript) => Transcript = transcript;
    public void ApplyExtractedText(string text) => ExtractedText = text;

    private Attachment(Guid id, Guid itemId, AttachmentKind kind, string storageRef, long? sizeBytes, string? contentType) : base(id)
    {
        ItemId = itemId; Kind = kind; StorageRef = storageRef;
        SizeBytes = sizeBytes; ContentType = contentType;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static Attachment Create(Guid itemId, AttachmentKind kind, string storageRef, long? sizeBytes = null, string? contentType = null) =>
        new(Guid.NewGuid(), itemId, kind, storageRef, sizeBytes, contentType);
}