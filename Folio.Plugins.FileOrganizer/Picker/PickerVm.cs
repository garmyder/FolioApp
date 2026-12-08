// Folio.Plugins.FileOrganizer/Picker/PickerVm.cs

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Contracts.DTOs;
using Folio.Plugins.FileOrganizer.Delete;

namespace Folio.Plugins.FileOrganizer.Picker;

/// <summary>
/// Drives the object picker: single-level folder browsing with a breadcrumb trail, and a
/// selection basket that persists across navigation. The basket can also be deleted from the library.
/// </summary>
/// <param name="treeBuilder"></param>
/// <param name="deletionService"></param>
public sealed partial class PickerVm(IPickerTreeBuilder treeBuilder, IBookDeletionService deletionService) : ObservableObject {
    // Checked nodes, independent of which folder is currently browsed. Reference equality
    // is safe here — the tree is built once, so the same node instances persist throughout.
    private readonly HashSet<PickerNode> _selectedNodes = new(ReferenceEqualityComparer.Instance);
    private PickerFolderNode _root = null!;

    public ObservableCollection<PickerFolderNode> Breadcrumb { get; } = [];
    public ObservableCollection<PickerTileVm> CurrentTiles { get; } = [];

    [ObservableProperty] private bool _isAllSelected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDelete))]
    private bool _isBusy;

    private bool _suppressToggleSideEffect;

    public bool Confirmed { get; private set; }

    /// <summary>
    /// True when something is checked and no deletion is in progress.
    /// </summary>
    public bool CanDelete => !IsBusy && _selectedNodes.Count > 0;

    /// <summary>
    /// Number of distinct books behind the checked nodes; a checked folder counts every book beneath it.
    /// </summary>
    public int SelectedBookCount => CollectBooks(_selectedNodes).Count;
    public event Action? CloseRequested;

    /// <summary>
    /// (Re)builds the tree and clears the selection basket. The folder the user is browsing is kept
    /// when it still exists, otherwise the nearest surviving ancestor is shown.
    /// </summary>
    public async Task LoadAsync(CancellationToken ct = default) {
        var visitedPaths = Breadcrumb.Skip(1).Select(folder => folder.RelativePath).ToList();

        _root = await treeBuilder.BuildAsync(ct);
        _selectedNodes.Clear();
        OnPropertyChanged(nameof(CanDelete));

        Breadcrumb.Clear();
        Breadcrumb.Add(_root);
        foreach (var path in visitedPaths) {
            var next = Breadcrumb[^1].Children
                .OfType<PickerFolderNode>()
                .FirstOrDefault(folder => string.Equals(folder.RelativePath, path, StringComparison.OrdinalIgnoreCase));
            if (next is null) break;

            Breadcrumb.Add(next);
        }

        RebuildTiles();
    }

    partial void OnIsAllSelectedChanged(bool value) {
        if (_suppressToggleSideEffect) return;
        foreach (var tile in CurrentTiles)
            tile.IsSelected = value;
    }

    [RelayCommand]
    private void NavigateInto(PickerNode node) {
        if (node is not PickerFolderNode folder) return;
        Breadcrumb.Add(folder);
        RebuildTiles();
    }

    [RelayCommand]
    private void NavigateToBreadcrumb(PickerFolderNode folder) {
        var index = Breadcrumb.IndexOf(folder);
        if (index < 0) return;

        while (Breadcrumb.Count > index + 1)
            Breadcrumb.RemoveAt(Breadcrumb.Count - 1);

        RebuildTiles();
    }

    private void RebuildTiles() {
        var currentFolder = Breadcrumb[^1];
        CurrentTiles.Clear();
        foreach (var node in currentFolder.Children)
            CurrentTiles.Add(new PickerTileVm(node, _selectedNodes.Contains(node), OnTileSelectionChanged));

        RecomputeIsAllSelected();
    }

    private void OnTileSelectionChanged(PickerNode node, bool isSelected) {
        if (isSelected) _selectedNodes.Add(node);
        else _selectedNodes.Remove(node);

        OnPropertyChanged(nameof(CanDelete));
        RecomputeIsAllSelected();
    }

    private void RecomputeIsAllSelected() {
        _suppressToggleSideEffect = true;
        IsAllSelected = CurrentTiles.Count > 0 && CurrentTiles.All(t => t.IsSelected);
        _suppressToggleSideEffect = false;
    }

    /// <summary>
    /// Returns the nodes currently checked across all visited folders, once the user confirms.
    /// </summary>
    public IReadOnlyList<PickerNode> GetSelectedNodes() => [.. _selectedNodes];

    /// <summary>
    /// Deletes every book behind the checked nodes (a checked folder means all books beneath it),
    /// then reloads the tree. Returns a per-book outcome so the caller can report failures.
    /// </summary>
    public async Task<IReadOnlyList<BookDeletionOutcome>> DeleteSelectedAsync(CancellationToken ct = default) {
        var books = CollectBooks(_selectedNodes);
        if (books.Count == 0) return [];

        IsBusy = true;
        try {
            var outcomes = await deletionService.DeleteAsync(books, ct);
            await LoadAsync(ct);
            return outcomes;
        } finally {
            IsBusy = false;
        }
    }

    // A file and its parent folder may both be checked, so books are de-duplicated by id.
    private static IReadOnlyList<BookDto> CollectBooks(IEnumerable<PickerNode> nodes) =>
        [.. nodes.SelectMany(BooksOf).DistinctBy(book => book.BookId)];

    private static IEnumerable<BookDto> BooksOf(PickerNode node) => node switch {
        PickerFolderNode folder => folder.BooksBeneath,
        PickerFileNode file => [file.Book],
        _ => []
    };

    [RelayCommand]
    private void Confirm() {
        Confirmed = true;
        CloseRequested?.Invoke();
    }

    [RelayCommand]
    private void Cancel() {
        Confirmed = false;
        CloseRequested?.Invoke();
    }
}
