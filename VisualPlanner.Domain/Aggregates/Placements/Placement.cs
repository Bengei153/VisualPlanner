using VisualPlanner.Domain.Common;

namespace VisualPlanner.Domain.Aggregates.Placements;

// Its own thin aggregate, not a child of View — a single drag is a single-row
// write, and shouldn't need to load a View's other 499 placements to do it.
public class Placement : AggregateRoot
{
    public Guid ViewId { get; private set; }
    public Guid ItemId { get; private set; }
    public double X { get; private set; }
    public double Y { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Placement() { }

    private Placement(Guid id, Guid viewId, Guid itemId, double x, double y) : base(id)
    {
        ViewId = viewId;
        ItemId = itemId;
        X = x;
        Y = y;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    // Only meaningful for Freeform-layoutMode views (FR-004) — the Application
    // handler checks View.LayoutMode before calling this; Placement itself
    // doesn't need the View loaded just to record a point.
    public static Placement Create(Guid viewId, Guid itemId, double x, double y) =>
        new(Guid.NewGuid(), viewId, itemId, x, y);

    public void MoveTo(double x, double y) { X = x; Y = y; UpdatedAt = DateTimeOffset.UtcNow; }
}