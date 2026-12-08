// Folio.Plugins.FileOrganizer/Picker/PickerNode.cs

using Folio.Contracts.DTOs;

namespace Folio.Plugins.FileOrganizer.Picker;

/// <summary>
/// A node in the virtual object tree shown by the picker — either a folder or a book file.
/// Built entirely from tracked books' catalog paths; untracked files never appear.
/// </summary>
public abstract record PickerNode {
    public required string Name { get; init; }
}

/// <summary>
/// A folder level in the virtual tree. Carries every book found anywhere beneath it,
/// used when the whole folder is selected as a single processing object.
/// </summary>
public sealed record PickerFolderNode : PickerNode {
    public required string RelativePath { get; init; }
    public IReadOnlyList<PickerNode> Children { get; init; } = [];
    public IReadOnlyList<BookDto> BooksBeneath { get; init; } = [];
}

/// <summary>
/// A single book file, as a leaf in the virtual tree.
/// </summary>
public sealed record PickerFileNode : PickerNode {
    public required BookDto Book { get; init; }
}
