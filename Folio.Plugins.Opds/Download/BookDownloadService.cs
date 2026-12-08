// Folio.Plugins.Opds/Download/BookDownloadService.cs

using System.IO;
using System.Net.Http;
using Folio.PluginApi;
using Folio.Plugins.Opds.Client;
using Folio.Plugins.Opds.Feed;

namespace Folio.Plugins.Opds.Download;

/// <summary>
/// Downloads books one at a time into the folder set in the settings. A book is first written to a temporary
/// folder outside the target and moved in only when complete, so the dropbox watcher never sees half a file.
/// Progress goes to the host status bar. Downloads belong to the plugin, not to the window: they continue
/// when the window is closed and are cancelled when the service is disposed.
/// </summary>
public sealed class BookDownloadService : IDisposable {
    private const int BufferSize = 81920;

    private static readonly string TempFolder = Path.Combine(Path.GetTempPath(), "Folio.Opds");

    private readonly IProgressReportingApi _hostProgress;
    private readonly ISettingsRegistrationApi _settingsApi;
    private readonly Action<string> _logError;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly CancellationTokenSource _shutdown = new();
    private int _pending; // queued and running downloads: the end of the whole batch is reported once

    public BookDownloadService(IProgressReportingApi hostProgress, ISettingsRegistrationApi settingsApi, Action<string> logError) {
        _hostProgress = hostProgress;
        _settingsApi = settingsApi;
        _logError = logError;

        CleanTempFolder();
    }

    /// <summary>
    /// Queues a download and returns the path of the saved file. The target folder is checked at once, before
    /// queueing. <paramref name="progress"/> receives 0-100, or null while the size is unknown;
    /// the first report means the download has started.
    /// </summary>
    public async Task<string> DownloadAsync(
        OpdsClient client, OpdsEntry entry, OpdsDownload download, IProgress<double?> progress, CancellationToken ct = default) {
        var folder = await GetTargetFolderAsync(ct);

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, _shutdown.Token);

        var message = "The download stopped unexpectedly.";
        var severity = PluginStatusSeverity.Error;

        void Report(double? percent) {
            progress.Report(percent);
            _hostProgress.ReportProgress($"Downloading: {entry.Title}", percent);
        }

        Interlocked.Increment(ref _pending);
        try {
            await _gate.WaitAsync(linked.Token);
            try {
                var path = await TransferAsync(client, entry, download, folder, Report, linked.Token);

                message = $"Downloaded: {entry.Title}";
                severity = PluginStatusSeverity.Success;
                return path;
            } finally {
                _gate.Release();
            }
        } catch (OpdsException ex) {
            message = ex.Message;
            _logError($"Download of \"{entry.Title}\" failed: {ex.Message}");
            throw;
        } catch (OperationCanceledException) {
            message = "Download cancelled.";
            severity = PluginStatusSeverity.Warning;
            throw;
        } finally {
            if (Interlocked.Decrement(ref _pending) == 0)
                _hostProgress.Complete(message, severity);
        }
    }

    /// <summary>Cancels everything queued or running.</summary>
    public void Dispose() => _shutdown.Cancel();

    private async Task<string> GetTargetFolderAsync(CancellationToken ct) {
        var folder = (await OpdsSettings.LoadAsync(_settingsApi, ct)).DownloadFolder;

        if (string.IsNullOrWhiteSpace(folder))
            throw new OpdsException("The download folder is not set: choose it on the Settings tab.");

        if (!Directory.Exists(folder))
            throw new OpdsException($"The download folder does not exist: {folder}");

        return folder;
    }

    private static async Task<string> TransferAsync(
        OpdsClient client, OpdsEntry entry, OpdsDownload download, string folder, Action<double?> report, CancellationToken ct) {
        report(null);
        using var response = await client.GetAsync(download.Href, ct);

        // A catalog may answer 200 with a web page (download limit, login) instead of the book.
        if (response.Content.Headers.ContentType?.MediaType is "text/html" or "application/xhtml+xml")
            throw new OpdsException("The catalog returned a web page instead of the book (a download limit or a login may be required).");

        Directory.CreateDirectory(TempFolder);
        var tempPath = Path.Combine(TempFolder, $"{Guid.NewGuid():N}.part");

        try {
            await using (var source = await response.Content.ReadAsStreamAsync(ct))
            await using (var target = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, useAsync: true)) {
                await CopyAsync(source, target, response.Content.Headers.ContentLength, report, ct);
            }

            return MoveToFolder(tempPath, folder, entry, download.Format);
        } catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException) {
            throw new OpdsException($"The download failed: {ex.Message}", ex);
        } finally {
            TryDelete(tempPath);
        }
    }

    private static async Task CopyAsync(Stream source, Stream target, long? total, Action<double?> report, CancellationToken ct) {
        var buffer = new byte[BufferSize];
        long copied = 0;
        var lastPercent = -1;

        int read;
        while ((read = await source.ReadAsync(buffer, ct)) > 0) {
            await target.WriteAsync(buffer.AsMemory(0, read), ct);
            copied += read;

            if (total is not > 0)
                continue;

            // Only when the whole percent changes: at most 100 reports per book.
            var percent = (int)(copied * 100 / total.Value);
            if (percent == lastPercent)
                continue;

            lastPercent = percent;
            report(percent);
        }
    }

    // The finished file is moved in under a free name: "Authors - Title.ext", then "... (2).ext", and so on.
    private static string MoveToFolder(string tempPath, string folder, OpdsEntry entry, OpdsFormat format) {
        var baseName = BookFileName.Build(entry);

        for (var attempt = 1; ; attempt++) {
            var name = attempt == 1 ? baseName : $"{baseName} ({attempt})";
            var destination = Path.Combine(folder, name + format.Extension);

            if (File.Exists(destination))
                continue;

            File.Move(tempPath, destination, overwrite: false);
            return destination;
        }
    }

    // Leftovers of a crash or a kill; nothing of the current run can be there yet.
    private static void CleanTempFolder() {
        try {
            if (!Directory.Exists(TempFolder))
                return;

            foreach (var file in Directory.EnumerateFiles(TempFolder, "*.part"))
                File.Delete(file);
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // Stale temporary files are harmless.
        }
    }

    private static void TryDelete(string path) {
        try {
            File.Delete(path);
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // Cleaned on the next start.
        }
    }
}
