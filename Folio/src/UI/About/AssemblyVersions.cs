// src/UI/About/AssemblyVersions.cs

using System.Reflection;

namespace Folio.UI.About;

/// <summary>Reads display versions from assemblies.</summary>
internal static class AssemblyVersions {
    /// <summary>
    /// Returns the informational version without the source revision suffix appended by the SDK,
    /// falling back to the assembly version.
    /// </summary>
    public static string Of(Assembly assembly) {
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                      ?? assembly.GetName().Version?.ToString()
                      ?? "n/a";

        return version.Split('+')[0];
    }
}
