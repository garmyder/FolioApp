// src/Infrastructure/Modules/ModuleManifest.cs

namespace Folio.Infrastructure.Modules;

/// <summary>The module.json file next to a module's assemblies.</summary>
internal sealed record ModuleManifest(
    string Id,
    string Name,
    string Version,
    string EntryAssembly,
    string EntryType,
    string MinFormatApiVersion);
