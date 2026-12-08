// Folio.Plugins.FileOrganizer/Picker/IPickerTreeBuilder.cs

namespace Folio.Plugins.FileOrganizer.Picker;

/// <summary>
/// Builds the virtual folder/file tree from the library's tracked books, rooted at the
/// library root. Reads only the catalog and book paths — never touches the file system directly.
/// </summary>
public interface IPickerTreeBuilder {
    Task<PickerFolderNode> BuildAsync(CancellationToken ct = default);
}
