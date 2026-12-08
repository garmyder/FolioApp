// src/Application/Organizing/Rules/RenamingContext.cs

namespace Folio.Application.Organizing.Rules;

/// <summary>
/// Immutable input passed through a renaming rule chain: the value being transformed
/// and the book data available to placeholder-based rules.
/// </summary>
internal sealed record RenamingContext(string CurrentValue, NamingBook Book) {
    public RenamingContext WithValue(string value) => this with { CurrentValue = value };
}
