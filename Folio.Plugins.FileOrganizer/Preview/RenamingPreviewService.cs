// Folio.Plugins.FileOrganizer/Preview/RenamingPreviewService.cs

using Folio.Contracts.DTOs;
using Folio.Contracts.Organizing;
using Folio.PluginApi;
using Folio.Plugins.FileOrganizer.Picker;

namespace Folio.Plugins.FileOrganizer.Preview;

/// <summary>
/// Default <see cref="IRenamingPreviewService"/>: translates the picker's nodes into selections for the
/// host, which runs the rules, and translates its answer back into the plugin's own preview models.
/// </summary>
/// <param name="organizer">The host's organizing rules API.</param>
public sealed class RenamingPreviewService(IOrganizerApi organizer) : IRenamingPreviewService {
    public async Task<IReadOnlyList<RenamingPreviewGroup>> GeneratePreviewAsync(
        IReadOnlyList<PickerNode> selectedNodes, CancellationToken ct = default) {
        var hostGroups = await organizer.PreviewAsync([.. selectedNodes.Select(ToSelection)], ct);

        // The host answers by book id; the UI models carry the full BookDto.
        var booksById = new Dictionary<long, BookDto>();
        foreach (var book in selectedNodes.SelectMany(BooksOf))
            booksById.TryAdd(book.BookId, book);

        return [.. hostGroups.Select(group => new RenamingPreviewGroup {
            SelectedNode = selectedNodes[group.SelectionIndex],
            BeforeName = group.BeforeName,
            AfterName = group.AfterName,
            AfterNameFallbackReason = group.AfterNameFallbackReason,
            Entries = [.. group.Entries.Select(entry => new RenamingPreviewEntry {
                Book = booksById[entry.BookId],
                CurrentPath = entry.CurrentPath,
                TargetPath = entry.TargetPath,
                Status = entry.Status,
                ErrorMessage = entry.ErrorMessage
            })]
        })];
    }

    private static OrganizerPreviewSelection ToSelection(PickerNode node) => node switch {
        PickerFileNode file => new OrganizerPreviewSelection(false, file.Name, string.Empty, [file.Book.BookId]),
        PickerFolderNode folder => new OrganizerPreviewSelection(
            true, folder.Name, folder.RelativePath, [.. folder.BooksBeneath.Select(b => b.BookId)]),
        _ => throw new NotSupportedException($"Unknown picker node type: {node.GetType().Name}")
    };

    private static IEnumerable<BookDto> BooksOf(PickerNode node) => node switch {
        PickerFileNode file => new[] { file.Book },
        PickerFolderNode folder => folder.BooksBeneath,
        _ => []
    };
}
