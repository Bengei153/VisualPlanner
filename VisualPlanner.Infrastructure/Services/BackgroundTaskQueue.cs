using System.Threading.Channels;
using VisualPlanner.Application.Common.Interfaces;

namespace VisualPlanner.Infrastructure.Services;

public class BackgroundTaskQueue : IBackgroundTaskQueue
{
    private readonly Channel<Func<IServiceProvider, CancellationToken, Task>> _queue =
        Channel.CreateUnbounded<Func<IServiceProvider, CancellationToken, Task>>();

    public void QueueBackgroundWorkItem(Func<IServiceProvider, CancellationToken, Task> workItem) => _queue.Writer.TryWrite(workItem);
    public Task<Func<IServiceProvider, CancellationToken, Task>> DequeueAsync(CancellationToken ct) => _queue.Reader.ReadAsync(ct).AsTask();
}