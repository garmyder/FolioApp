// Folio.Formats.Pdf/EmbeddedDependencyResolver.cs

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.Loader;

namespace Folio.Formats.Pdf;

/// <summary>
/// Resolves PdfPig assemblies embedded into this module, so the module ships as a single dll.
/// </summary>
internal static class EmbeddedDependencyResolver {
    private static readonly Assembly Self = typeof(EmbeddedDependencyResolver).Assembly;

    /// <summary>
    /// Subscribes to the Resolving event of the context the module is loaded into.
    /// Runs automatically the first time the module assembly is used.
    /// </summary>
    [SuppressMessage("Usage", "CA2255",
        Justification = "The hook must run before any PdfPig type is touched; the module is loaded only by the Folio host.")]
    internal static void Register() =>
        (AssemblyLoadContext.GetLoadContext(Self) ?? AssemblyLoadContext.Default).Resolving += OnResolving;

    /// <summary>
    /// Loads a requested assembly from the embedded resources; returns null for anything not embedded.
    /// </summary>
    private static Assembly? OnResolving(AssemblyLoadContext context, AssemblyName name) {
        using var stream = Self.GetManifestResourceStream($"{name.Name}.dll");
        return stream is null ? null : context.LoadFromStream(stream);
    }
}
