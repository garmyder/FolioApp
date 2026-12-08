// Folio.Plugins.Converter/Fb2ConverterCliConverter.cs

using System.Diagnostics;
using System.IO;

namespace Folio.Plugins.Converter;

/// <summary>
/// Wraps FB2Converter (fb2c.exe) — a single self-contained tool that converts FB2
/// to EPUB, KEPUB, MOBI or AZW3 with no external dependencies. One instance per
/// target format; all instances share the same executable.
/// </summary>
internal sealed class Fb2ConverterCliConverter(
    string exePath,
    string formatCode,
    string targetFormatLabel,
    string targetExtension) : IFb2Converter {
    public string TargetFormatLabel => targetFormatLabel;
    public string TargetExtension => targetExtension;

    public bool IsAvailable => !string.IsNullOrWhiteSpace(exePath) && File.Exists(exePath);

    public async Task ConvertAsync(string sourceFb2Path, string destinationPath, CancellationToken ct = default) {
        if (!IsAvailable)
            throw new InvalidOperationException(
                $"{TargetFormatLabel} converter is unavailable — check the fb2c.exe path in plugin settings.");

        var workDir = Directory.CreateTempSubdirectory("folio-convert-");
        try {
            // Work around an fb2c.exe author-parsing quirk before invoking it —
            // see Fb2AuthorNameNormalizer for details.
            var normalizedSourcePath = Fb2AuthorNameNormalizer.EnsureNormalized(sourceFb2Path, workDir.FullName);

            await RunProcessAsync(normalizedSourcePath, workDir.FullName, ct);

            // fb2c writes {destinationDir}/{sourceBaseName}.{ext} — it takes a
            // destination directory, not an explicit output file name.
            var producedPath = Path.Combine(
                workDir.FullName, Path.GetFileNameWithoutExtension(normalizedSourcePath) + TargetExtension);

            if (!File.Exists(producedPath))
                throw new InvalidOperationException(
                    $"{TargetFormatLabel} conversion reported success, but produced no output file.");

            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            File.Move(producedPath, destinationPath, overwrite: true);
        } finally {
            workDir.Delete(recursive: true);
        }
    }

    private async Task RunProcessAsync(string sourcePath, string destinationDir, CancellationToken ct) {
        var psi = new ProcessStartInfo(exePath) {
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("convert");
        psi.ArgumentList.Add("--to");
        psi.ArgumentList.Add(formatCode);
        psi.ArgumentList.Add("--ow"); // overwrite if destination already exists
        psi.ArgumentList.Add("--nodirs"); // flat output — irrelevant scratch-dir structure
        psi.ArgumentList.Add(sourcePath);
        psi.ArgumentList.Add(destinationDir);

        using var process = Process.Start(psi)
                            ?? throw new InvalidOperationException($"Failed to start '{exePath}'.");

        await process.WaitForExitAsync(ct);

        // Exit code intentionally not checked — the produced-file check in
        // ConvertAsync is the real success signal, consistent with prior converters.
    }
}
