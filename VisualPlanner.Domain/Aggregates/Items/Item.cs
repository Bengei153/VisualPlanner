using System.Net.Mail;
using VisualPlanner.Domain.Common;
using VisualPlanner.Domain.Enums;

namespace VisualPlanner.Domain.Aggregates.Items;

public class Item : AggregateRoot
{
    public Guid ProjectId { get; private set; }
    public string Type { get; private set; } = null!;      // FR-002
    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public Guid? ParentId { get; private set; }             // FR-005

    private readonly List<string> _tags = new();
    public IReadOnlyCollection<string> Tags => _tags.AsReadOnly();

    private readonly List<Attachment> _attachments = new(); // FR-003, child entity
    public IReadOnlyCollection<Attachment> Attachments => _attachments.AsReadOnly();

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ModifiedAt { get; private set; }

    private Item() { }

    private Item(Guid id, Guid projectId, string type, string title, string body, Guid? parentId) : base(id)
    {
        ProjectId = projectId;
        Type = string.IsNullOrWhiteSpace(type) ? throw new ArgumentException("Type is required.", nameof(type)) : type;
        Title = title ?? string.Empty;
        Body = body ?? string.Empty;
        ParentId = parentId;
        CreatedAt = ModifiedAt = DateTimeOffset.UtcNow;
    }

    public static Item Create(Guid projectId, string type, string title = "", string body = "", Guid? parentId = null) =>
        new(Guid.NewGuid(), projectId, type, title, body, parentId);

    // FR-005 / FR-025. Cycle prevention (FR-022) is NOT checked here — it needs
    // visibility across every Item in the project, which is why it lives in
    // IItemHierarchyService instead. The application handler calls that service
    // first, then calls Reparent only once it's known safe.
    public void Reparent(Guid? newParentId)
    {
        if (newParentId == Id) throw new InvalidOperationException("An item cannot be its own parent.");
        ParentId = newParentId;
        Touch();
    }

    public void Edit(string title, string body)
    {
        Title = title ?? string.Empty;
        Body = body ?? string.Empty;
        Touch();
    }

    public void AddTag(string tag)
    {
        if (!string.IsNullOrWhiteSpace(tag) && !_tags.Contains(tag)) _tags.Add(tag);
        Touch();
    }

    public void RemoveTag(string tag) { _tags.Remove(tag); Touch(); }

    // FR-003 / FR-018 / FR-019 / FR-023: owned by Item, deleted with it.
    public Attachment AddAttachment(AttachmentKind kind, string storageRef, long? sizeBytes = null, string? contentType = null)
    {
        var attachment = Attachment.Create(Id, kind, storageRef, sizeBytes, contentType);
        _attachments.Add(attachment);
        Touch();
        return attachment;
    }

    public void RemoveAttachment(Guid attachmentId) { _attachments.RemoveAll(a => a.Id == attachmentId); Touch(); }

    private void Touch() => ModifiedAt = DateTimeOffset.UtcNow;
}