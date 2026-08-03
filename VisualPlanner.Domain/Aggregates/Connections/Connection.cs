using VisualPlanner.Domain.Common;
using VisualPlanner.Domain.Enums;

namespace VisualPlanner.Domain.Aggregates.Connections;

public interface IConnectionRepository
{
    Task<Connection?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Connection>> GetByProjectIdAsync(Guid projectId, CancellationToken ct = default);
    Task<IReadOnlyList<Connection>> GetTouchingItemAsync(Guid itemId, CancellationToken ct = default);
    void Add(Connection connection);
    void Remove(Connection connection);
}

public class Connection : AggregateRoot
{
    public Guid ProjectId { get; private set; }
    public Guid SourceItemId { get; private set; }
    public Guid TargetItemId { get; private set; }
    public ConnectionDirection Direction { get; private set; } // FR-008
    public string? Label { get; private set; }

    private Connection() { }

    private Connection(Guid id, Guid projectId, Guid sourceItemId, Guid targetItemId,
        ConnectionDirection direction, string? label) : base(id)
    {
        if (sourceItemId == targetItemId) throw new InvalidOperationException("An item cannot connect to itself.");
        ProjectId = projectId;
        SourceItemId = sourceItemId;
        TargetItemId = targetItemId;
        Direction = direction;
        Label = label;
    }

    // FR-006 / FR-009: nothing here references ParentId — independent of nesting by construction.
    public static Connection Create(Guid projectId, Guid sourceItemId, Guid targetItemId,
        ConnectionDirection direction = ConnectionDirection.None, string? label = null) =>
        new(Guid.NewGuid(), projectId, sourceItemId, targetItemId, direction, label);

    public void SetDirection(ConnectionDirection direction) => Direction = direction;
    public void SetLabel(string? label) => Label = label;
}