using TruffleBites.Core.Abstractions;

namespace TruffleBites.UI.Shared;

/// <summary>Fills in director and runtime for a list of rows in the background, a few at a time.</summary>
public sealed class MovieDetailsBackfill(IMovieDetailsProvider provider)
{
    private const int MaxParallel = 4; // be polite to TMDB

    public async Task RunAsync(
        IReadOnlyList<IDetailsTarget> targets, Action<string?> reportProgress, CancellationToken ct)
    {
        var done = 0;
        reportProgress(targets.Count > 0 ? $"Loading details 0/{targets.Count}" : null);

        using var gate = new SemaphoreSlim(MaxParallel);
        try
        {
            await Task.WhenAll(targets.Select(async target =>
            {
                await gate.WaitAsync(ct);
                try
                {
                    target.ApplyDetails(await provider.GetDetailsAsync(target.Id, ct));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Leave this row's director and runtime blank; one bad movie shouldn't stop the rest.
                }
                finally
                {
                    gate.Release();
                    done++;
                    reportProgress(done < targets.Count ? $"Loading details {done}/{targets.Count}" : null);
                }
            }));
        }
        catch (OperationCanceledException)
        {
            // A refresh started while this was still running.
        }
    }
}