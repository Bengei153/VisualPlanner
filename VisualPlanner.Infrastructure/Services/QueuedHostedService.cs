using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VisualPlanner.Application.Common.Interfaces;

namespace VisualPlanner.Infrastructure.Services;

// In-memory, single-process — fine for a solo deployment. If this ever needs
// to survive a restart or run across multiple instances, that's the point to
// bring in Hangfire (flagged as the likely stack early on); not justified by
// the load this app has today, so not adding that weight prematurely.
public class QueuedHostedService : BackgroundService
{
    private readonly IBackgroundTaskQueue _queue;
    private readonly IServiceProvider _services;
    private readonly ILogger<QueuedHostedService> _logger;

    public QueuedHostedService(IBackgroundTaskQueue queue, IServiceProvider services, ILogger<QueuedHostedService> logger)
    {
        _queue = queue; _services = services; _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var workItem = await _queue.DequeueAsync(stoppingToken);
            try { await workItem(_services, stoppingToken); }
            catch (Exception ex) { _logger.LogError(ex, "Background attachment processing failed."); }
        }
    }
}