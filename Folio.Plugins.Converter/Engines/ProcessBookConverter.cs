// Folio.Plugins.Converter/Engines/ProcessBookConverter.cs

using System.Diagnostics;
using System.IO;
using Folio.Plugins.Converter.Abstractions;
using Folio.Plugins.Converter.Profiles;

namespace Folio.Plugins.Converter.Engines;

/// <summary>Profile-driven converter that runs an external CLI process.</summary>
public sealed class ProcessBookConverter(ConverterProfile profile) : IBookConverter {
    private readonly string? _exePath = ExecutableLocator.Resolve(profile.ExePath);

    public string Id => profile.Id;
    public string DisplayName => profile.DisplayName;
    public int Priority => profile.Priority;
    public bool IsAvailable => profile.Enabled && _exePath is not null;
    public IReadOnlyList<ConversionRoute> Routes { get; } = profile.ToConversionRoutes();

    public async Task ConvertAsync(ConversionRoute route, string sourcePath, string destinationPath, CancellationToken ct = default) {
        var args = profile.Routes.First(r => r.From == route.From && r.To == route.To).Args;

        var startInfo = new ProcessStartInfo(_exePath!) {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        // Tokens are split before substitution, so paths with spaces need no quoting.
        foreach (var token in args.Split(' ', StringSplitOptions.RemoveEmptyEntries)) {
            startInfo.ArgumentList.Add(token.Replace("{input}", sourcePath).Replace("{output}", destinationPath));
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Cannot start {DisplayName}.");
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(profile.TimeoutSeconds));

        // Both streams are read concurrently to avoid a pipe-buffer deadlock.
        var stdout = process.StandardOutput.ReadToEndAsync(cts.Token);
        var stderr = process.StandardError.ReadToEndAsync(cts.Token);

        try {
            await process.WaitForExitAsync(cts.Token);
            await Task.WhenAll(stdout, stderr);
        } catch (OperationCanceledException) {
            process.Kill(entireProcessTree: true);
            throw ct.IsCancellationRequested
                ? new OperationCanceledException(ct)
                : new TimeoutException($"{DisplayName} timed out after {profile.TimeoutSeconds}s.");
        }

        if (process.ExitCode != 0) {
            // Some tools (kindling) explain the failure on stdout, so a short tail of it is appended.
            var reason = string.Join(" | ", new[] { await stderr, await stdout }
                .SelectMany(text => text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .TakeLast(6));
            throw new InvalidOperationException($"{DisplayName} exited with code {process.ExitCode}: {reason}");
        }
        if (!File.Exists(destinationPath)) {
            throw new FileNotFoundException($"{DisplayName} reported success but produced no output.", destinationPath);
        }
    }
}
