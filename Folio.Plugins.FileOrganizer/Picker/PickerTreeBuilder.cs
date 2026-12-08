// Folio.Plugins.FileOrganizer/Picker/PickerTreeBuilder.cs

using Folio.Contracts.DTOs;
using Folio.PluginApi;

namespace Folio.Plugins.FileOrganizer.Picker;

/// <summary>
/// Default <see cref="IPickerTreeBuilder"/> implementation. Assembles the tree from each
/// tracked book's relative path, splitting it into folder segments plus a leaf file name.
/// </summary>
/// <param name="catalog"></param>
/// <param name="fileOrganizer"></param>
public sealed class PickerTreeBuilder(IBookCatalogApi catalog, IFileOrganizerApi fileOrganizer) : IPickerTreeBuilder {
    // Mutable working node used only during assembly; converted to the immutable
    // PickerFolderNode record once the whole tree has been built.
    private sealed class MutableFolder {
        public Dictionary<string, MutableFolder> Subfolders { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<PickerFileNode> Files { get; } = [];
        public List<BookDto> BooksBeneath { get; } = [];
    }

    public async Task<PickerFolderNode> BuildAsync(CancellationToken ct = default) {
        var books = await catalog.GetBooksAsync(ct);
        var root = new MutableFolder();

        foreach (var book in books) {
            ct.ThrowIfCancellationRequested();
            var relativePath = await fileOrganizer.GetBookFilePathAsync(book.BookId, ct);
            InsertBook(root, relativePath, book);
        }

        return ToImmutable(root, name: string.Empty, relativePath: string.Empty);
    }

    private static void InsertBook(MutableFolder root, string relativePath, BookDto book) {
        var segments = relativePath.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
        var current = root;
        current.BooksBeneath.Add(book);

        // All segments except the last one are folder levels; the last is the file name.
        for (var i = 0; i < segments.Length - 1; i++) {
            var folderName = segments[i];
            if (!current.Subfolders.TryGetValue(folderName, out var next)) {
                next = new MutableFolder();
                current.Subfolders[folderName] = next;
            }

            current = next;
            current.BooksBeneath.Add(book);
        }

        var fileName = segments.Length > 0 ? segments[^1] : relativePath;
        current.Files.Add(new PickerFileNode { Name = StripStorageSuffix(fileName), Book = book });
    }

    private static PickerFolderNode ToImmutable(MutableFolder folder, string name, string relativePath) {
        List<PickerNode> children = [
            .. folder.Subfolders
                .OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
                .Select(PickerNode (kv) => ToImmutable(kv.Value, kv.Key, CombinePath(relativePath, kv.Key))),
            .. folder.Files.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
        ];

        return new PickerFolderNode {
            Name = name, RelativePath = relativePath, Children = children, BooksBeneath = folder.BooksBeneath
        };
    }

    private static string CombinePath(string parentPath, string segment) =>
        parentPath.Length == 0 ? segment : $"{parentPath}\\{segment}";

    // Strips the DB-internal "::..." suffix some stored paths carry — display only.
    // The book's real path used for processing still comes straight from IFileOrganizerApi.
    private static string StripStorageSuffix(string name) {
        var separatorIndex = name.IndexOf("::", StringComparison.Ordinal);
        return separatorIndex < 0 ? name : name[..separatorIndex];
    }
}
