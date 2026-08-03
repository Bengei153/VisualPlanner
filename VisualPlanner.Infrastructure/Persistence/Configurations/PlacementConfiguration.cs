using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VisualPlanner.Domain.Aggregates.Placements;

public class PlacementConfiguration : IEntityTypeConfiguration<Placement>
{
    public void Configure(EntityTypeBuilder<Placement> builder)
    {
        builder.ToTable("Placements");
        builder.HasKey(p => p.Id);
        builder.HasIndex(p => new { p.ViewId, p.ItemId }).IsUnique(); // FR-004
        builder.HasIndex(p => p.ItemId);
    }
}