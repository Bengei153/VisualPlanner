using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VisualPlanner.Domain.Aggregates.Items;

namespace VisualPlanner.Infrastructure.Persistence.Configurations;

public class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("Items");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Type).IsRequired().HasMaxLength(100);
        builder.Property(i => i.Title).HasMaxLength(500);
        builder.HasIndex(i => i.ProjectId);
        builder.HasIndex(i => i.ParentId); // FR-005 tree lookups

        // Restrict, not Cascade: FR-023's deletion cascade is orchestrated
        // explicitly in the Application layer (DeleteItemCommand). A DB-level
        // cascade here would let a raw delete bypass the confirmation step
        // entirely — this makes that fail loudly instead.
        builder.HasOne<Item>().WithMany().HasForeignKey(i => i.ParentId).OnDelete(DeleteBehavior.Restrict);

        // Tags: a scalar list, not worth its own table — stored delimited,
        // mapped straight to the private backing field.
        builder.Property<List<string>>("_tags")
            .HasColumnName("Tags")
            .HasConversion(
                v => string.Join('\u001F', v),
                v => v.Length == 0 ? new List<string>() : v.Split('\u001F', StringSplitOptions.None).ToList())
            .Metadata.SetValueComparer(new ValueComparer<List<string>>(
                (a, b) => a!.SequenceEqual(b!),
                a => a.Aggregate(0, (h, s) => HashCode.Combine(h, s.GetHashCode())),
                a => a.ToList()));

        // Attachments: a real child entity (own Id/lifecycle) — a proper
        // table + FK, not an owned value type.
        builder.HasMany(i => i.Attachments).WithOne().HasForeignKey(a => a.ItemId).OnDelete(DeleteBehavior.Cascade);
        builder.Metadata.FindNavigation(nameof(Item.Attachments))!.SetPropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class AttachmentConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable("Attachments");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.StorageRef).IsRequired();
        builder.Property(a => a.Kind).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(a => a.ItemId);
    }
}