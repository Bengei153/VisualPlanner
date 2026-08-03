using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VisualPlanner.Domain.Aggregates.Connections;
using VisualPlanner.Domain.Aggregates.Items;

public class ConnectionConfiguration : IEntityTypeConfiguration<Connection>
{
    public void Configure(EntityTypeBuilder<Connection> builder)
    {
        builder.ToTable("Connections");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Direction).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Label).HasMaxLength(200);
        builder.HasIndex(c => c.ProjectId);
        builder.HasIndex(c => c.SourceItemId);
        builder.HasIndex(c => c.TargetItemId);
        builder.HasOne<Item>().WithMany().HasForeignKey(c => c.SourceItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Item>().WithMany().HasForeignKey(c => c.TargetItemId).OnDelete(DeleteBehavior.Restrict);
    }
}