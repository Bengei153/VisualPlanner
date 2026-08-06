using VisualPlanner.Application.Common.Interfaces;

namespace VisualPlanner.Infrastructure.Services;

// FR-018 — real transcription needs a speech-to-text provider decision that's
// yours to make (Whisper API, Azure Speech, etc.). Everything around this —
// upload, storage, async queueing, the peek panel's polling/processing state
// — works end to end today; only this one call is a stand-in.
public class PlaceholderTranscriptionPort : ITranscriptionPort
{
    public Task<string> TranscribeAsync(string storageRef, CancellationToken ct = default) =>
        Task.FromResult("[Transcription service not yet configured — placeholder so the pipeline is testable end to end.]");
}