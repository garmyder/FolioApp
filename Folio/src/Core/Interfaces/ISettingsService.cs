// src/Core/Interfaces/ISettingsService.cs

using Folio.Core.Settings;

namespace Folio.Core.Interfaces;

/// <summary>
/// Loads and persists <see cref="AppSettings"/> from/to the <c>"AppState"</c> section
/// of <c>appsettings.json</c>.
/// Operates via <c>System.Text.Json</c> directly — never touches the <c>"Serilog"</c>
/// section managed by <c>IConfiguration</c>.
/// </summary>
public interface ISettingsService {
    /// <summary>Reads the <c>"AppState"</c> section from disk. Returns defaults when the file or section is absent.</summary>
    AppSettings Load();

    /// <summary>
    /// Merges <paramref name="settings"/> back into <c>appsettings.json</c>,
    /// preserving all other top-level JSON sections.
    /// </summary>
    Task SaveAsync(AppSettings settings, CancellationToken ct = default);
}
