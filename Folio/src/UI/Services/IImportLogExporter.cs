// src/UI/Services/IImportLogExporter.cs

using Folio.UI.Models;

namespace Folio.UI.Services;

/// <summary>Exports import log entries to a file.</summary>
public interface IImportLogExporter {
    /// <summary>Writes the entries to the given file, replacing its content.</summary>
    Task ExportAsync(string filePath, IReadOnlyCollection<ImportLogEntry> entries, CancellationToken ct = default);
}
