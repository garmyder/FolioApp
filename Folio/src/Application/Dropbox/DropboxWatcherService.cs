// src/Application/Dropbox/DropboxWatcherService.cs

using System.IO;
using Folio.Core.Interfaces;
using Folio.Core.IO;
using Folio.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Folio.Application.Dropbox;

/// <summary>
/// Polls the current library's dropbox folder and tries to import its books on every check,
/// once nothing is being copied into it. Books that cannot be imported stay in the dropbox and are
/// retried, so a later change (a duplicate deleted from the library, a fixed rule) lets them through.
/// Singleton; started once after startup and stopped on exit.
/// </summary>
internal sealed class DropboxWatcherService(
    AppSettings settings,
    ICurrentLibraryContext currentLibrary,
    ILibraryWorkGate gate,
    IServiceScopeFactory scopeFactory,
    IDropboxActivityReporter reporter,
    DropboxIssueLog issueLog,
    ILogger<DropboxWatcherService> logger) : IAsyncDisposable {
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(10);

    /// <summary>What a check saw: which library and dropbox folder, and the folder's content.</summary>
    private sealed record Observation(string LibraryPath, string Folder, DropboxSnapshot Snapshot);

    /// <summary>Forwards reports synchronously, so the final report can never overtake a progress one.</summary>
    private sealed class InlineProgress<T>(Action<T> handler) : IProgress<T> {
        public void Report(T value) => handler(value);
    }

    private readonly CancellationTokenSource _cts = new();
    private Task? _loop;
    private Observation? _previous;
    private string? _lastWarning;
    private string? _lastPassFailure;

    /// <summary>Starts polling; calling it again has no effect.</summary>
    public void Start() => _loop ??= Task.Run(() => RunLoopAsync(_cts.Token));

    public async ValueTask DisposeAsync() {
        // ConfigureAwait(false) on every await: the caller (App.OnExit) blocks the UI thread on this
        // method, so a continuation posted back to the UI context would never run (deadlock).
        await _cts.CancelAsync().ConfigureAwait(false);

        if (_loop is not null)
            await Task.WhenAny(_loop, Task.Delay(StopTimeout)).ConfigureAwait(false);

        // Disposing under a still-running loop would make it throw; leave the token source then.
        if (_loop is null || _loop.IsCompleted)
            _cts.Dispose();
    }

    private async Task RunLoopAsync(CancellationToken ct) {
        while (!ct.IsCancellationRequested) {
            try {
                await TickAsync(ct);
            } catch (OperationCanceledException) when (ct.IsCancellationRequested) {
                return;
            } catch (Exception ex) {
                logger.LogError(ex, "Dropbox check failed");
            }

            try {
                // Read each time, so a changed interval applies without a restart.
                var seconds = Math.Clamp(
                    settings.DropboxPollIntervalSeconds,
                    AppSettings.MinDropboxPollIntervalSeconds,
                    AppSettings.MaxDropboxPollIntervalSeconds);

                await Task.Delay(TimeSpan.FromSeconds(seconds), ct);
            } catch (OperationCanceledException) {
                return;
            }
        }
    }

    private async Task TickAsync(CancellationToken ct) {
        // Held for the whole check: a library switch cannot happen halfway through,
        // and no manual import overlaps. Busy gate - skip, the next tick retries.
        using var lease = gate.TryEnter();
        if (lease is null) return;

        // No active library (first run): there is nothing to import into.
        if (currentLibrary.DbFilePath is not { } libraryPath)
            return;

        if (!settings.DropboxFolderByLibrary.TryGetValue(libraryPath, out var dropboxFolder)
            || string.IsNullOrWhiteSpace(dropboxFolder))
            return; // dropbox is off for this library

        if (!settings.ImportFolderByLibrary.TryGetValue(libraryPath, out var libraryFolder)
            || string.IsNullOrWhiteSpace(libraryFolder)) {
            WarnOnce($"Dropbox is set for '{libraryPath}', but the library has no folder to import into.");
            return;
        }

        if (!Directory.Exists(dropboxFolder)) {
            WarnOnce($"Dropbox folder '{dropboxFolder}' does not exist.");
            return;
        }

        if (FolderPaths.Overlap(dropboxFolder, libraryFolder)) {
            WarnOnce($"Dropbox folder '{dropboxFolder}' and library folder '{libraryFolder}' must not contain each other.");
            return;
        }

        var observation = new Observation(libraryPath, dropboxFolder, DropboxSnapshot.Take(dropboxFolder));
        var isStable = observation == _previous;
        _previous = observation;

        // Wait until nothing is being copied into the dropbox (the content is the same on two
        // consecutive checks), then try to import on every check.
        if (observation.Snapshot.FileCount == 0) {
            issueLog.Reset(); // nothing left to report on: a file that comes back is logged again
            return;
        }

        if (!isStable) return;

        await RunPassAsync(dropboxFolder, libraryFolder, ct);
    }

    private async Task RunPassAsync(string dropboxFolder, string libraryFolder, CancellationToken ct) {
        reporter.PassStarted();

        try {
            await using var scope = scopeFactory.CreateAsyncScope();
            var importer = scope.ServiceProvider.GetRequiredService<IDropboxImporter>();

            var report = await importer.ImportAsync(
                dropboxFolder, libraryFolder, new InlineProgress<DropboxProgress>(reporter.PassProgress), ct);

            reporter.PassCompleted(report);
            _lastPassFailure = null;
        } catch (OperationCanceledException) when (ct.IsCancellationRequested) {
            throw;
        } catch (Exception ex) {
            // A persistent failure (e.g. a locked database) repeats on every poll: full error once, then Debug.
            logger.Log(ex.Message == _lastPassFailure ? LogLevel.Debug : LogLevel.Error, ex, "Dropbox import pass failed");
            _lastPassFailure = ex.Message;
            reporter.PassFailed(ex.Message);
        }
    }

    /// <summary>Logs a configuration problem once, not on every tick.</summary>
    private void WarnOnce(string message) {
        if (message == _lastWarning) return;

        _lastWarning = message;
        logger.LogWarning("{Message}", message);
    }
}
