namespace VisualPlanner.Application.Common.Interfaces;

// FR-014 — provider (Claude, etc.) is an Infrastructure decision, not Application's concern.
public interface IAiSuggestionPort
{
    Task<IReadOnlyList<SuggestedAction>> GenerateSuggestionsAsync(Guid projectId, CancellationToken ct = default);
}
public record SuggestedAction(Guid Id, Guid? RelatedItemId, string Kind, string Description);

public interface ITranscriptionPort       // FR-018
{
    Task<string> TranscribeAsync(string storageRef, CancellationToken ct = default);
}

public interface IPdfTextExtractionPort   // FR-019
{
    Task<string> ExtractTextAsync(string storageRef, CancellationToken ct = default);
}

public interface ILayoutEnginePort        // FR-016 — algorithm choice is swappable
{
    IReadOnlyDictionary<Guid, (double X, double Y)> ComputeLayout(
        IReadOnlyCollection<Guid> itemIds,
        IReadOnlyCollection<(Guid Source, Guid Target)> connections);
}
public interface IItemReadService
{
    Task<IReadOnlyList<ItemListDto>> GetProjectItemsAsync(Guid projectId, CancellationToken ct);
}
public record ItemListDto(Guid Id, string Type, string Title, Guid? ParentId);

public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string fileExtension, CancellationToken ct = default);
    Task<Stream> OpenReadAsync(string storageRef, CancellationToken ct = default);
}

// FR-018/019 — "may complete asynchronously" needs somewhere to run outside
// the request. Standard ASP.NET Core hosted-service pattern, no new infra.
public interface IBackgroundTaskQueue
{
    void QueueBackgroundWorkItem(Func<IServiceProvider, CancellationToken, Task> workItem);
    Task<Func<IServiceProvider, CancellationToken, Task>> DequeueAsync(CancellationToken ct);
}