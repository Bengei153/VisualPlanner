using VisualPlanner.Domain.Common;
using VisualPlanner.Domain.Enums;

namespace VisualPlanner.Domain.Aggregates.Views;

public class View : AggregateRoot
{
    public Guid ProjectId { get; private set; }
    public ViewType Type { get; private set; }
    public string Name { get; private set; } = null!;
    public ViewLayoutMode LayoutMode { get; private set; } // FR-004 / FR-011

    private View() { }

    private View(Guid id, Guid projectId, ViewType type, string name, ViewLayoutMode layoutMode) : base(id)
    {
        ProjectId = projectId;
        Type = type;
        Name = name;
        LayoutMode = layoutMode;
    }

    public static View CreateFlow(Guid projectId, string name = "Flow") =>
        new(Guid.NewGuid(), projectId, ViewType.Flow, name, ViewLayoutMode.Freeform);

    public static View CreateFileStructure(Guid projectId, string name = "File Structure") =>
        new(Guid.NewGuid(), projectId, ViewType.FileStructure, name, ViewLayoutMode.Tree);
}