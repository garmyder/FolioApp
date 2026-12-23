// src/UI/Models/ImportLogEntry.cs

using Folio.Core.Domain;

namespace Folio.UI.Models;

/// <summary>Represents a single processed book entry shown in the Import Log tab.</summary>
public sealed record ImportLogEntry(
    ImportStatus Status,
    string? Author,
    string? Title,
    string? FilePath,
    string? Error) {
    public string StatusLabel => Status switch {
        ImportStatus.Added => "Added",
        ImportStatus.Updated => "Updated",
        ImportStatus.Skipped => "Skipped",
        ImportStatus.Failed => "Failed",
        _ => "?"
    };

    /// <summary>Display string: "Author — Title", omitting missing parts.</summary>
    public string DisplayName =>
        string.Join(" — ", new[] { Author, Title }.Where(s => !string.IsNullOrEmpty(s)));
}
