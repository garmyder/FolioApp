// Folio.Plugins.Converter/OutputPathResolver.cs

using System.IO;
using Folio.Contracts.DTOs;
using Folio.Naming;
using Folio.PluginApi;

namespace Folio.Plugins.Converter;

/// <summary>
/// Resolves output paths for books from the path templates. Placeholder substitution is done by the host,
/// so the tokens and the first-author rule are defined in one place.
/// </summary>
/// <param name="settings">Converter settings holding the templates and the output root.</param>
/// <param name="organizer">Host API that substitutes the placeholder tokens.</param>
/// <param name="transliterator">Applied to the relative path when transliteration is enabled; otherwise null.</param>
internal sealed class OutputPathResolver(
    ConverterSettings settings,
    IOrganizerApi organizer,
    ITransliterator? transliterator) {

    /// <summary>
    /// Builds the destination file path. Books with several authors use the multi-author template.
    /// </summary>
    /// <exception cref="PluginOperationException">The template cannot be resolved for this book.</exception>
    public async Task<string> ResolveAsync(BookDto book, string targetExtension, CancellationToken ct = default) {
        var template = book.AuthorIds.Count > 1 ? settings.MultiAuthorPathTemplate : settings.PathTemplate;
        var relative = await organizer.ResolveTemplateAsync(template, book.BookId, ct);

        if (settings.TransliterateFolderNames && transliterator is not null)
            relative = transliterator.Transliterate(relative);

        var sanitized = PathSanitizer.SanitizeRelativePath(relative);
        return Path.Combine(settings.OutputRootDirectory, sanitized + targetExtension);
    }
}
