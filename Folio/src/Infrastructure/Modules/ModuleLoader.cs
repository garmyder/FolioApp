// src/Infrastructure/Modules/ModuleLoader.cs

using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using Folio.Formats.Abstractions;
using Microsoft.Extensions.Logging;

namespace Folio.Infrastructure.Modules;

/// <summary>Loads format modules from the modules folder at startup; a broken module is logged and skipped.</summary>
internal sealed class ModuleLoader(ILogger<ModuleLoader> logger) {
    private const string ManifestFileName = "module.json";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Each subfolder of <paramref name="directory"/> that holds a module.json is one module.</summary>
    public void LoadAll(string directory, IFormatRegistry registry) {
        if (!Directory.Exists(directory)) {
            logger.LogInformation("Modules folder '{Directory}' does not exist; no format modules were loaded", directory);
            return;
        }

        foreach (var folder in Directory.EnumerateDirectories(directory).Order()) {
            var manifestPath = Path.Combine(folder, ManifestFileName);
            if (!File.Exists(manifestPath)) continue;

            try {
                registry.Register(Load(folder, manifestPath));
            } catch (Exception ex) {
                logger.LogError(ex, "The format module in '{Folder}' was skipped", folder);
            }
        }
    }

    private IFormatModule Load(string folder, string manifestPath) {
        var manifest = JsonSerializer.Deserialize<ModuleManifest>(File.ReadAllText(manifestPath), JsonOptions)
                       ?? throw new InvalidDataException("module.json is empty.");

        CheckCompatibility(manifest);

        // The entry assembly must be a plain file name inside the module folder.
        if (Path.GetFileName(manifest.EntryAssembly) != manifest.EntryAssembly)
            throw new InvalidDataException($"EntryAssembly '{manifest.EntryAssembly}' must be a file name.");

        var entryPath = Path.Combine(folder, manifest.EntryAssembly);
        var context = new ModuleLoadContext(entryPath);

        try {
            var assembly = context.LoadFromAssemblyPath(entryPath);
            var type = assembly.GetType(manifest.EntryType, throwOnError: true)!;

            if (Activator.CreateInstance(type) is not IFormatModule module)
                throw new InvalidDataException($"'{manifest.EntryType}' does not implement IFormatModule.");

            logger.LogInformation(
                "Format module '{Name}' {Version} loaded: {Formats}",
                manifest.Name, manifest.Version, string.Join(", ", module.Formats.Select(f => f.Id)));

            return module;
        } catch (TypeLoadException) {
            // The usual cause: the module and the host were built against different copies of the contract assembly.
            logger.LogError(
                "Host contract: {Contract}; IFormatModule is in namespace '{Namespace}'; loaded by the module: {Loaded}",
                Describe(typeof(IFormatModule).Assembly),
                typeof(IFormatModule).Namespace,
                string.Join("; ", context.Assemblies.Select(Describe)));
            throw;
        }
    }

    /// <summary>Identifies an assembly by its full name and owning load context; valid in single-file apps, where Location is empty.</summary>
    private static string Describe(Assembly assembly) =>
        $"{assembly.GetName()} in '{AssemblyLoadContext.GetLoadContext(assembly)?.Name ?? "unnamed"}'";

    // Modules built for another major API version are not binary compatible.
    private static void CheckCompatibility(ModuleManifest manifest) {
        var required = Version.Parse(manifest.MinFormatApiVersion);
        var current = FormatApi.Current;

        if (required.Major != current.Major || required > current)
            throw new InvalidDataException(
                $"Module '{manifest.Name}' needs format API {required}, but the host provides {current}.");
    }
}
