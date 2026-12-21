// src/UI/Services/CsvImportLogExporter.cs

using System.Globalization;
using System.IO;
using System.Text;
using Folio.UI.Models;

namespace Folio.UI.Services;

/// <summary>Exports import log entries as an Excel-friendly CSV file.</summary>
internal sealed class CsvImportLogExporter : IImportLogExporter {
    // Excel splits columns by the system list separator.
    private static readonly string Separator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;

    /// <inheritdoc />
    public Task ExportAsync(
        string filePath, IReadOnlyCollection<ImportLogEntry> entries, CancellationToken ct = default) {
        var rows = entries
            .Select(e => ToRow(e.StatusLabel, e.Author, e.Title, e.FilePath, e.Error))
            .Prepend(ToRow("Status", "Author", "Title", "File Path", "Error"));

        // Encoding.UTF8 emits a BOM, without which Excel garbles Cyrillic text.
        return File.WriteAllLinesAsync(filePath, rows, Encoding.UTF8, ct);
    }

    /// <summary>Joins escaped values into one CSV row.</summary>
    private static string ToRow(params string?[] values) =>
        string.Join(Separator, values.Select(Escape));

    /// <summary>Quotes a value and neutralizes text that Excel would evaluate as a formula.</summary>
    private static string Escape(string? value) {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (value[0] is '=' or '+' or '-' or '@') value = $"'{value}";
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
