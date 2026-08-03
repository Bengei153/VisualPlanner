using VisualPlanner.Domain.Common;

namespace VisualPlanner.Domain.Aggregates.Projects;

public class Project : AggregateRoot
{
    public string Name { get; private set; } = null!;
    public string? DomainKey { get; private set; }   // FR-001
    public DateTimeOffset CreatedAt { get; private set; }

    private Project() { } // EF Core

    private Project(Guid id, string name, string? domainKey) : base(id)
    {
        Name = string.IsNullOrWhiteSpace(name)
            ? throw new ArgumentException("Project name is required.", nameof(name))
            : name;
        DomainKey = domainKey;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static Project Create(string name, string? domainKey = null) =>
        new(Guid.NewGuid(), name, domainKey);

    public void Rename(string name) =>
        Name = string.IsNullOrWhiteSpace(name)
            ? throw new ArgumentException("Project name is required.", nameof(name))
            : name;
}