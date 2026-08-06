using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using VisualPlanner.Application.Common.Interfaces;

namespace VisualPlanner.Infrastructure.Services;

public class PdfPigTextExtractionPort : IPdfTextExtractionPort
{
    private readonly IFileStorage _storage;
    public PdfPigTextExtractionPort(IFileStorage storage) => _storage = storage;

    public async Task<string> ExtractTextAsync(string storageRef, CancellationToken ct = default)
    {
        await using var stream = await _storage.OpenReadAsync(storageRef, ct);
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory, ct); // PdfPig needs seekable content
        memory.Position = 0;

        using var document = PdfDocument.Open(memory);
        // ContentOrderTextExtractor, not page.Text directly — PdfPig's own docs
        // warn page.Text doesn't reliably preserve reading order.
        return string.Join("\n\n", document.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));
    }
}