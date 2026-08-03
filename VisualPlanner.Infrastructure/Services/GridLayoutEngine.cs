using VisualPlanner.Application.Common.Interfaces;

namespace VisualPlanner.Infrastructure.Services;

// v1 placeholder — arranges items in a simple grid. Connections aren't used
// yet but stay in the signature so a future force-directed/hierarchical
// implementation can swap in without changing ILayoutEnginePort or its callers.
public class GridLayoutEngine : ILayoutEnginePort
{
    private const double Spacing = 200;
    private const int ColumnCount = 5;

    public IReadOnlyDictionary<Guid, (double X, double Y)> ComputeLayout(
        IReadOnlyCollection<Guid> itemIds,
        IReadOnlyCollection<(Guid Source, Guid Target)> connections)
    {
        var positions = new Dictionary<Guid, (double X, double Y)>();
        var index = 0;
        foreach (var itemId in itemIds)
        {
            positions[itemId] = (index % ColumnCount * Spacing, index / ColumnCount * Spacing);
            index++;
        }
        return positions;
    }
}