// Folio.Plugins.Converter/Execution/ConversionPipeline.cs

using System.IO;
using Folio.Plugins.Converter.Extensions;
using Folio.Plugins.Converter.Selection;

namespace Folio.Plugins.Converter.Execution;

/// <summary>Runs a conversion plan through temporary files and publishes the result atomically.</summary>
public static class ConversionPipeline {
    public static async Task RunAsync(ConversionPlan plan, string sourcePath, string destinationPath, CancellationToken ct = default) {
        var tempDir = Directory.CreateTempSubdirectory("folio-convert-");
        try {
            var input = sourcePath;
            for (var i = 0; i < plan.Steps.Count; i++) {
                var (converter, route) = plan.Steps[i];
                var output = Path.Combine(tempDir.FullName, $"step{i}{route.To.GetExtension()}");
                await converter.ConvertAsync(route, input, output, ct);
                input = output;
            }

            // The destination is touched only after the whole chain succeeded.
            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            File.Move(input, destinationPath, overwrite: true);
        } finally {
            tempDir.Delete(recursive: true);
        }
    }
}
