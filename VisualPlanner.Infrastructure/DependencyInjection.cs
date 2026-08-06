using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VisualPlanner.Application.Common.Interfaces;
using VisualPlanner.Domain.Aggregates.Connections;
using VisualPlanner.Domain.Aggregates.Items;
using VisualPlanner.Domain.Aggregates.Placements;
using VisualPlanner.Domain.Aggregates.Projects;
using VisualPlanner.Domain.Aggregates.Views;
using VisualPlanner.Domain.Services;
using VisualPlanner.Infrastructure.Persistence;
using VisualPlanner.Infrastructure.Persistence.Repositories;
using VisualPlanner.Infrastructure.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(o => o.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services.AddScoped<IItemRepository, ItemRepository>();
        services.AddScoped<IConnectionRepository, ConnectionRepository>();
        services.AddScoped<IViewRepository, ViewRepository>();
        services.AddScoped<IPlacementRepository, PlacementRepository>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IItemReadService, ItemReadService>();

        services.AddScoped<IItemHierarchyService, ItemHierarchyService>();
        services.AddScoped<IItemDeletionPlanner, ItemDeletionPlanner>();

        services.AddScoped<ILayoutEnginePort, GridLayoutEngine>();

        services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
        services.AddHostedService<QueuedHostedService>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<IPdfTextExtractionPort, PdfPigTextExtractionPort>();
        services.AddScoped<ITranscriptionPort, PlaceholderTranscriptionPort>();

        return services;
    }
}