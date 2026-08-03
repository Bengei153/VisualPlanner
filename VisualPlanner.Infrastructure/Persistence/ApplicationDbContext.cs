using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;
using VisualPlanner.Application.Common.Interfaces;

namespace VisualPlanner.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IUnitOfWork
{
    public DbSet<Domain.Aggregates.Projects.Project> Projects => Set<Domain.Aggregates.Projects.Project>();
    public DbSet<Domain.Aggregates.Items.Item> Items => Set<Domain.Aggregates.Items.Item>();
    public DbSet<Domain.Aggregates.Connections.Connection> Connections => Set<Domain.Aggregates.Connections.Connection>();
    public DbSet<Domain.Aggregates.Views.View> Views => Set<Domain.Aggregates.Views.View>();
    public DbSet<Domain.Aggregates.Placements.Placement> Placements => Set<Domain.Aggregates.Placements.Placement>();

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder) =>
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) => await base.SaveChangesAsync(ct);
}