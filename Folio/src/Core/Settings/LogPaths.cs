// src/Core/Settings/LogPaths.cs

using System.IO;

namespace Folio.Core.Settings;

/// <summary>Location of the application log, shared by the logger setup and the About window.</summary>
public static class LogPaths {
    public static string Folder { get; } = Path.Combine(AppContext.BaseDirectory, "logs");

    public static string FilePath { get; } = Path.Combine(Folder, "app.log");
}
