using Microsoft.Extensions.Configuration;
using VisualPlanner.Application.Common.Interfaces;

namespace VisualPlanner.Infrastructure.Services;

// v1 storage — local disk, outside wwwroot so uploads are never served as
// static content directly. Swappable to S3/Azure Blob later without any
// change outside this class, same as ILayoutEnginePort's pattern.
public class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;

    public LocalFileStorage(IConfiguration configuration)
    {
        _rootPath = configuration["Storage:LocalPath"] ?? Path.Combine(AppContext.BaseDirectory, "App_Data", "attachments");
        Directory.CreateDirectory(_rootPath);
    }

    public async Task<string> SaveAsync(Stream content, string fileExtension, CancellationToken ct = default)
    {
        var storageRef = $"{Guid.NewGuid()}{fileExtension}";
        await using var fileStream = File.Create(Path.Combine(_rootPath, storageRef));
        await content.CopyToAsync(fileStream, ct);
        return storageRef;
    }

    public Task<Stream> OpenReadAsync(string storageRef, CancellationToken ct = default) =>
        Task.FromResult<Stream>(File.OpenRead(Path.Combine(_rootPath, storageRef)));
}