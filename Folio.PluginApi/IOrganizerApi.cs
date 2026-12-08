// Folio.PluginApi/IOrganizerApi.cs

using System.Windows;
using Folio.Contracts.Organizing;

namespace Folio.PluginApi;

/// <summary>
/// The host's file-organizing rules. The host owns the rules, their storage, the editor and the rule
/// engine; a plugin is only a front end that previews the rules' effect and opens the editor.
/// </summary>
public interface IOrganizerApi {
    /// <summary>
    /// Shows the host's Naming Rules window modally over <paramref name="owner"/> and returns when it is closed.
    /// </summary>
    /// <returns>True if the rules or the collision strategy were changed while it was open.</returns>
    Task<bool> ShowRulesEditorAsync(Window owner);

    /// <summary>
    /// Simulates the enabled rule sets (in stored order) and the collision strategy over the selections,
    /// without touching the disk. Throws <see cref="PluginOperationException"/> if the library has no folder configured.
    /// </summary>
    Task<IReadOnlyList<OrganizerPreviewGroup>> PreviewAsync(
        IReadOnlyList<OrganizerPreviewSelection> selections, CancellationToken ct = default);

    /// <summary>
    /// Placeholder tokens (e.g. "{AuthorName}") that naming templates may contain, in display order.
    /// </summary>
    IReadOnlyList<string> PlaceholderTokens { get; }

    /// <summary>
    /// Substitutes the placeholder tokens of <paramref name="template"/> with the values of a library book.
    /// {AuthorName} lists every author; {AuthorFirstName} and {AuthorLastName} take the first one.
    /// Throws <see cref="PluginOperationException"/> if the book is not found or a used token cannot be
    /// resolved (e.g. the book has no authors).
    /// </summary>
    Task<string> ResolveTemplateAsync(string template, long bookId, CancellationToken ct = default);
}
