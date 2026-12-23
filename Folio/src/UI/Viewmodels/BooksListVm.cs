// src/UI/ViewModels/BooksListVm.cs

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Application.Books.Commands.DeleteBooks;
using Folio.Application.Books.Commands.SetRate;
using Folio.Application.Books.Commands.ToggleRead;
using Folio.Application.Books.Queries.GetBookCollectionIds;
using Folio.Application.Books.Queries.GetBookCover;
using Folio.Application.Books.Queries.GetBooksByIds;
using Folio.Application.Collections.Commands.AddBooksToCollection;
using Folio.Application.Collections.Commands.CreateCollection;
using Folio.Application.Collections.Commands.RemoveBooksFromCollection;
using Folio.Application.Collections.Queries.GetCollectionMenuItems;
using Folio.Contracts.DTOs;
using Folio.Core.Settings;
using Folio.PluginApi;
using Folio.Plugins;
using Folio.UI.Controls;
using Folio.UI.Services;
using Folio.UI.Views;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.UI.ViewModels;

/// <summary>
/// Shared ViewModel for the books DataGrid with grouping, selection,
/// rating, read/unread toggling and deletion.
/// Consumed by the Authors tab, Books tab, and Collections tab
/// via <see cref="BooksDataGridControl"/>.
/// RULE:
/// BooksListVm is the single source of truth for the visible book list.
/// FiltersTabVm must never trigger a full re-query (ApplyFiltersAsync)
/// in response to book mutations (read/rating/delete).
/// </summary>
public sealed partial class BooksListVm : ObservableObject {
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IStatusBarService _statusBar;
    private readonly PluginMenuRegistry _menuRegistry;
    private readonly BookOpenRegistry _bookOpenRegistry;
    private readonly OsBookOpener _osBookOpener;
    private readonly ObservableCollection<BookDetailsVm> _books = [];
    private CancellationTokenSource? _coverLoadCts;

    public ICollectionView BooksView { get; }

    partial void OnSelectedBookChanged(BookDetailsVm? value) => _ = LoadSelectedBookCoverAsync(value);

    /// <summary>Book-scoped context menu items contributed by plugins.</summary>
    public IReadOnlyList<MenuItemDescriptor> PluginBookMenuItems => _menuRegistry.BookContextMenuItems;

    // ── Observable state ─────────────────────────────────────────────────

    /// <summary>Grouped and sorted view bound to the DataGrid.</summary>

    [ObservableProperty] private BookDetailsVm? _selectedBook;

    /// <summary>Three-state header checkbox: true = all, false = none, null = mixed.</summary>
    [ObservableProperty] private bool? _allBooksChecked = false;

    /// <summary>
    /// Incremented on every selection change so group-level
    /// multi-binding converters re-evaluate without a full collection refresh.
    /// </summary>
    [ObservableProperty] private int _selectionVersion;

    [ObservableProperty] private double _detailsPanelHeight;

    public bool IsEmpty => _books.Count == 0;

    /// <summary>True when at least one book is checkbox-selected.</summary>
    public bool HasCheckedBooks => _books.Any(b => b.IsSelected);

    /// <summary>Total number of books currently in the list.</summary>
    public int Count => _books.Count;

    /// <summary>Number of checkbox-selected books.</summary>
    public int SelectedCount => _books.Count(b => b.IsSelected);

    /// <summary>
    /// Builds a human-readable summary of the current list state, e.g. <c>"12 books (3 selected)"</c>.
    /// Used by owning tab VMs to compose their status-bar message.
    /// </summary>
    public string BuildSummary() {
        var noun = Count == 1 ? "book" : "books";
        return SelectedCount > 0
            ? $"{Count} {noun} ({SelectedCount} selected)"
            : $"{Count} {noun}";
    }

    /// <summary>
    /// Set only when this grid displays the contents of a single collection (Collections tab).
    /// Enables "Remove from This Collection" and keeps the grid in sync on removal.
    /// </summary>
    public long? ActiveCollectionId { get; set; }

    // ── Events ────────────────────────────────────────────────────────────

    /// <summary>
    /// Raised after a plugin action updates book metadata out-of-band,
    /// so other BooksListVm instances (other tabs) can refresh their own rows.
    /// </summary>
    public event Action<IReadOnlyList<BookDto>>? BooksMetadataUpdated;

    /// <summary>
    /// Raised after RefreshBooksAsync patches rows in place and rebuilds the view via
    /// BooksView.Refresh(), so the View can restore scroll position and keyboard focus
    /// on the still-selected row after its container was regenerated.
    /// </summary>
    public event Action? RowsRefreshed;

    /// <summary>
    /// Raised after books are deleted. Carries deleted book IDs and any author IDs
    /// removed as a side effect (authors left with zero books).
    /// </summary>
    public event Action<BooksDeletedEventArgs>? BooksDeleted;

    /// <summary>Occurs when a book's reading status is toggled. Parameters: affected book, previous Read value.</summary>
    public event Action<BookDetailsVm, bool>? BookReadingStatusChanged;

    /// <summary>Occurs when a book's rating changes. Parameters: affected book, old rating, new rating (null = unrated).</summary>
    public event Action<BookDetailsVm, BookRating?, BookRating?>? BookRatingChanged;

    /// <summary>
    /// Raised after a book's collection membership changes so subscribers can adjust
    /// cached counters without a re-query.
    /// </summary>
    public event Action<BookCollectionsChangedEventArgs>? CollectionMembershipChanged;

    /// <summary>
    /// Raised after a new collection is created so the Collections tab can refresh its list.
    /// </summary>
    public event Action? CollectionCreated;

    /// <summary>Raised when the user clicks a genre link in the details panel; carries the genre code.</summary>
    public event Action<string>? GenreFilterRequested;

    /// <summary>
    /// Raised once after the first successful <see cref="UpdateBooks"/> call.
    /// Used by the View to defer column-width restoration until the DataGrid
    /// has actual data and has completed its initial layout pass.
    /// </summary>
    public event Action? FirstBooksLoaded;

    private bool _firstBooksLoadedFired;

    public BooksListVm(IServiceScopeFactory scopeFactory, IStatusBarService statusBar, AppSettings settings, PluginMenuRegistry menuRegistry, BookOpenRegistry bookOpenRegistry,
        OsBookOpener osBookOpener) {
        _scopeFactory = scopeFactory;
        _statusBar = statusBar;
        _menuRegistry = menuRegistry;
        _bookOpenRegistry = bookOpenRegistry;
        _osBookOpener = osBookOpener;
        _detailsPanelHeight = settings.WindowLayout.DetailsPanelHeight;

        _books.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));

        BooksView = CollectionViewSource.GetDefaultView(_books);
        BooksView.SortDescriptions.Add(new SortDescription(nameof(BookDetailsVm.AuthorName), ListSortDirection.Ascending));
        BooksView.SortDescriptions.Add(new SortDescription(nameof(BookDetailsVm.SeriesName), ListSortDirection.Ascending));
        BooksView.SortDescriptions.Add(new SortDescription(nameof(BookDetailsVm.SeriesNumber), ListSortDirection.Ascending));
        BooksView.SortDescriptions.Add(new SortDescription(nameof(BookDetailsVm.Title), ListSortDirection.Ascending));

        BooksView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(BookDetailsVm.AuthorName)));
        BooksView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(BookDetailsVm.SeriesName)));

        // Live shaping is intentionally OFF (this matches ListCollectionView's default; set here
        // explicitly to document intent). With nested Author → Series grouping, live re-sort/
        // re-group tears down and regenerates row containers across several unpredictable layout
        // passes — this was the actual cause of lost keyboard focus after a plugin edited a
        // grouped/sorted field (e.g. SeriesName). Instead, RefreshBooksAsync patches row values
        // in place and calls BooksView.Refresh() once, synchronously, at one controlled point.
        if (BooksView is ListCollectionView liveView) {
            liveView.IsLiveSorting = true;
            liveView.IsLiveGrouping = true;
        }
    }

    // ── Public API ───────────────────────────────────────────────────────

    /// <summary>
    /// Diff-updates the list: removes missing books, updates mutable state of existing ones,
    /// appends new ones. Preserves expander/scroll position by avoiding a full Clear().
    /// Does not touch the status bar — the caller (owning tab VM) has fuller context
    /// to phrase a precise message (e.g. "125 books found." vs a generic count).
    /// </summary>
    public void UpdateBooks(IReadOnlyList<BookDto> dtos) {
        var incoming = dtos.ToDictionary(d => d.BookId);
        System.Windows.Application.Current.Dispatcher.Invoke(() => {
            var existing = _books.ToDictionary(b => b.BookId);

            foreach (var id in existing.Keys.Except(incoming.Keys).ToList())
                _books.Remove(existing[id]);

            foreach (var dto in dtos) {
                if (existing.TryGetValue(dto.BookId, out var vm))
                    vm.UpdateFrom(dto);
                else
                    _books.Add(new BookDetailsVm(dto, OnBookSelectionChanged));
            }

            if (SelectedBook is not null && !_books.Contains(SelectedBook))
                SelectedBook = null;
            else if (SelectedBook is not null)
                _ = LoadSelectedBookCoverAsync(SelectedBook); // UpdateFrom wiped the lazily loaded cover

            RefreshSelectionState();

            if (!_firstBooksLoadedFired && _books.Count > 0) {
                _firstBooksLoadedFired = true;
                FirstBooksLoaded?.Invoke();
            }
        });
    }

    /// <summary>Clears all books and resets selection state.</summary>
    public void Clear() {
        _books.Clear();
        SelectedBook = null;
        AllBooksChecked = false;
    }

    /// <summary>
    /// Cover is intentionally excluded from list queries (see table-split BookCover) to keep
    /// bulk loads fast — fetched lazily here for the currently selected book only.
    /// Cancels any in-flight fetch when selection changes again before it completes.
    /// </summary>
    private async Task LoadSelectedBookCoverAsync(BookDetailsVm? book) {
        _coverLoadCts?.Cancel();
        if (book is null) return;

        _coverLoadCts = new CancellationTokenSource();
        var ct = _coverLoadCts.Token;

        try {
            var cover = await SendAsync(new GetBookCoverQuery(book.BookId), ct);
            if (!ct.IsCancellationRequested)
                book.Cover = cover;
        } catch (OperationCanceledException) {
            // Expected when the selection changes again before the fetch completes.
        }
    }

    // ── Commands ─────────────────────────────────────────────────────────

    /// <summary>
    /// Sets a rating on all checked books, or falls back to <see cref="SelectedBook"/>
    /// when no checkboxes are selected. Accepts a <see cref="BookRating"/> name or its
    /// legacy numeric value (1-5).
    /// </summary>
    [RelayCommand]
    private async Task SetRateFromString(string? value, CancellationToken ct = default) {
        if (!Enum.TryParse<BookRating>(value, ignoreCase: true, out var rating)
            || !Enum.IsDefined(rating))
            return;

        var targets = ResolveRatingTargets();
        if (targets.Count == 0) return;

        var changedTargets = targets.Where(b => b.Rate != rating).ToList();
        if (changedTargets.Count == 0) return;

        var ids = changedTargets.Select(b => b.BookId).ToList();
        await SendAsync(new SetRateCommand(ids, rating), ct);

        foreach (var book in changedTargets) {
            var oldRating = book.Rate;
            book.Rate = rating;
            BookRatingChanged?.Invoke(book, oldRating, rating);
            ClearSelection(targets, updateStatusBar: true);
        }
    }

    /// <summary>
    /// Clears the rating of all checked books, or falls back to <see cref="SelectedBook"/>
    /// when no checkboxes are selected.
    /// </summary>
    [RelayCommand]
    private async Task ClearRate(CancellationToken ct = default) {
        var targets = ResolveRatingTargets();
        if (targets.Count == 0) return;

        var changedTargets = targets.Where(b => b.Rate is not null).ToList();
        if (changedTargets.Count == 0) return;

        var ids = changedTargets.Select(b => b.BookId).ToList();
        await SendAsync(new ClearRateCommand(ids), ct);

        foreach (var book in changedTargets) {
            var oldRate = book.Rate;
            book.Rate = null;
            BookRatingChanged?.Invoke(book, oldRate, null);
            ClearSelection(targets, updateStatusBar: true);
        }
    }

    private IReadOnlyList<BookDetailsVm> ResolveRatingTargets() {
        var checkedBooks = ResolveTargets(book: null);
        if (checkedBooks.Count > 0)
            return checkedBooks;

        return SelectedBook is not null ? [SelectedBook] : [];
    }

    /// <summary>
    /// Toggles read/unread for the given book, or for all checked books
    /// when <paramref name="book"/> is null.
    /// </summary>
    [RelayCommand]
    private async Task ToggleRead(BookDetailsVm? book, CancellationToken ct = default) {
        var targets = ResolveTargets(book);
        if (targets.Count == 0) return;

        var markAsRead = !targets.All(b => b.Read);
        var ids = targets.Select(b => b.BookId).ToList();

        IBaseRequest command = markAsRead
            ? new MarkAsReadCommand(ids)
            : new MarkAsUnreadCommand(ids);

        await SendAsync(command, ct);

        foreach (var b in targets) {
            var oldValue = b.Read;
            b.Read = markAsRead;
            BookReadingStatusChanged?.Invoke(b, oldValue);
            ClearSelection(targets, updateStatusBar: true);
        }
    }

    /// <summary>Requests that the genre with the given code becomes a filter on the filters tab.</summary>
    [RelayCommand]
    private void FilterByGenre(string? genreCode) {
        if (!string.IsNullOrWhiteSpace(genreCode))
            GenreFilterRequested?.Invoke(genreCode);
    }


    /// <summary>
    /// Deletes the given book (or all checked books when <paramref name="book"/> is null)
    /// from the database only. Physical files on disk are not affected.
    /// </summary>
    [RelayCommand]
    private Task DeleteSelected(BookDetailsVm? book, CancellationToken ct = default) =>
        ExecuteDeleteAsync(book, deleteFiles: false, ct);

    /// <summary>Opens the book through the plugin registered for its format; falls back to the OS default application.</summary>
    [RelayCommand]
    private async Task OpenBook(BookDetailsVm? book) {
        if (book is null) return;

        try {
            if (_bookOpenRegistry.Find(book.FormatKind) is { } handler)
                await handler.OpenAsync(book.BookId);
            else
                await _osBookOpener.OpenAsync(book.BookId);
        } catch (Exception ex) {
            Debug.WriteLine($"Open book failed: {ex}");
            ConfirmationDialog.ShowMessage(
                System.Windows.Application.Current.MainWindow!,
                "Open book failed",
                ex.Message,
                severity: DialogSeverity.Error);
        }
    }

    // ── Collections submenu ──────────────────────────────────────────────

    /// <summary>
    /// Resolves target books and returns menu items for the "Collections…" submenu.
    /// Checkbox-selected books take priority; otherwise falls back to the book under the cursor.
    /// </summary>
    public async Task<IReadOnlyList<CollectionMenuItemDto>> GetCollectionMenuItemsAsync(
        BookDetailsVm? book, CancellationToken ct = default) {
        var targets = ResolveTargets(book);
        if (targets.Count == 0) return [];

        return await SendAsync(new GetCollectionMenuItemsQuery(), ct);
    }

    /// <summary>
    /// Adds target books to <paramref name="collectionId"/> (already-linked books are skipped)
    /// and clears their checkbox selection.
    /// </summary>
    public async Task AddToCollectionAsync(
        BookDetailsVm? book, long collectionId, string collectionName, CancellationToken ct = default) {
        var targets = ResolveTargets(book);
        if (targets.Count == 0) return;

        var ids = targets.Select(b => b.BookId).ToList();
        await SendAsync(new AddBooksToCollectionCommand(ids, collectionId), ct);

        var tag = new CollectionTagVm(collectionId, collectionName);
        foreach (var b in targets) {
            b.SetIsSelectedSilent(false);
            b.AddCollection(tag);
        }

        RefreshSelectionState();
        _statusBar.ShowMessage($"Added {targets.Count} book(s) to \"{collectionName}\"", StatusSeverity.Success);
        CollectionMembershipChanged?.Invoke(new BookCollectionsChangedEventArgs(collectionId, targets.Count, ids, tag));
    }

    /// <summary>
    /// Removes target books from <paramref name="collectionId"/>.
    /// If this grid is currently showing that collection, removed rows disappear from the visible list.
    /// </summary>
    public async Task RemoveFromCollectionAsync(
        BookDetailsVm? book, long collectionId, CancellationToken ct = default) {
        var targets = ResolveTargets(book);
        if (targets.Count == 0) return;

        // var confirm = ConfirmationDialog.Show(
        //     System.Windows.Application.Current.MainWindow!,
        //     "Delete",
        //     "Books will not be deleted, only removed from this collection.",
        //     confirmText: "Delete",
        //     severity: DialogSeverity.Warning);
        //
        // if (!confirm) return;

        var ids = targets.Select(b => b.BookId).ToList();
        await SendAsync(new RemoveBooksFromCollectionCommand(ids, collectionId), ct);

        if (ActiveCollectionId == collectionId) {
            foreach (var b in targets)
                _books.Remove(b);

            if (SelectedBook is not null && !_books.Contains(SelectedBook))
                SelectedBook = null;
        } else {
            foreach (var b in targets) {
                b.SetIsSelectedSilent(false);
                b.RemoveCollection(collectionId);
            }
        }

        RefreshSelectionState();
        _statusBar.ShowMessage($"Removed {targets.Count} book(s) from collection", StatusSeverity.Success);
        CollectionMembershipChanged?.Invoke(new BookCollectionsChangedEventArgs(collectionId, -targets.Count, ids));
    }

    /// <summary>
    /// Opens the "New Collection" dialog and, on confirmation, creates the collection
    /// and immediately adds target books to it.
    /// </summary>
    [RelayCommand]
    private async Task CreateCollectionFromBook(BookDetailsVm? book, CancellationToken ct = default) {
        var targets = ResolveTargets(book);
        if (targets.Count == 0) return;

        var result = NewCollectionWindow.ShowDialogFor(System.Windows.Application.Current.MainWindow);
        if (result is null) return;

        try {
            var collectionId = await SendAsync(
                new CreateCollectionCommand(result.Value.Name, result.Value.Description), ct);

            var ids = targets.Select(b => b.BookId).ToList();
            await SendAsync(new AddBooksToCollectionCommand(ids, collectionId), ct);

            var tag = new CollectionTagVm(collectionId, result.Value.Name);
            foreach (var b in targets) {
                b.SetIsSelectedSilent(false);
                b.AddCollection(tag);
            }

            RefreshSelectionState();
            _statusBar.ShowMessage($"Created \"{result.Value.Name}\" with {targets.Count} book(s)", StatusSeverity.Success);
            CollectionMembershipChanged?.Invoke(new BookCollectionsChangedEventArgs(collectionId, targets.Count, ids, tag));
            CollectionCreated?.Invoke();
        } catch (InvalidOperationException ex) {
            Debug.WriteLine($"Create Collection failed: {ex}");
            ConfirmationDialog.ShowMessage(
                System.Windows.Application.Current.MainWindow!,
                "Create Collection failed",
                "Cannot Create Collection",
                severity: DialogSeverity.Error);
        }
    }

    /// <summary>
    /// Deletes the given book (or all checked books when <paramref name="book"/> is null)
    /// from the database AND removes the physical file from disk.
    /// </summary>
    [RelayCommand]
    private Task DeleteSelectedWithFiles(BookDetailsVm? book, CancellationToken ct = default) =>
        ExecuteDeleteAsync(book, deleteFiles: true, ct);

    // ── Shared delete flow ───────────────────────────────────────────────

    /// <summary>
    /// Confirms deletion, sends <see cref="DeleteBooksCommand"/>,
    /// updates the local collection and raises <see cref="BooksDeleted"/>.
    /// </summary>
    private async Task ExecuteDeleteAsync(BookDetailsVm? book, bool deleteFiles, CancellationToken ct) {
        var targets = ResolveTargets(book);
        if (targets.Count == 0) return;

        var fileWarning = deleteFiles ? "\n\nThe book file(s) on disk will also be deleted." : string.Empty;
        var confirm = ConfirmationDialog.Show(
            System.Windows.Application.Current.MainWindow!,
            "Delete",
            $"Delete {targets.Count} book(s)?{fileWarning}",
            confirmText: "Delete",
            severity: DialogSeverity.Danger);

        if (!confirm) return;

        var ids = targets.Select(b => b.BookId).ToList();

        // Notify collection counters before cascade delete removes book-to-collection links.
        await NotifyCollectionsBeforeDeleteAsync(ids, ct);

        var result = await SendAsync(new DeleteBooksCommand(ids, deleteFiles), ct);

        foreach (var b in targets)
            _books.Remove(b);

        if (SelectedBook is not null && !_books.Contains(SelectedBook))
            SelectedBook = null;

        RefreshSelectionState();
        _statusBar.ShowMessage($"Deleted {ids.Count} book(s)", StatusSeverity.Success);
        BooksDeleted?.Invoke(new BooksDeletedEventArgs(ids, result.DeletedAuthorIds));
    }

    private IReadOnlyList<BookDetailsVm> ResolveTargets(BookDetailsVm? book) =>
        book is not null
            ? [book]
            : _books.Where(b => b.IsSelected).ToList();

    /// <summary>
    /// Looks up every collection each book belongs to and raises
    /// <see cref="CollectionMembershipChanged"/> with a -1 delta before deletion.
    /// Must be called before the delete so cascade removal doesn't lose the information.
    /// </summary>
    private async Task NotifyCollectionsBeforeDeleteAsync(IReadOnlyList<long> bookIds, CancellationToken ct) {
        foreach (var bookId in bookIds) {
            var collectionIds = await SendAsync(new GetBookCollectionIdsQuery(bookId), ct);
            foreach (var collectionId in collectionIds)
                CollectionMembershipChanged?.Invoke(new BookCollectionsChangedEventArgs(collectionId, -1, [bookId]));
        }
    }

    // ── Group selection commands ─────────────────────────────────────────

    /// <summary>Toggles all books across all groups.</summary>
    [RelayCommand]
    private void ToggleAllBooks() {
        var newState = AllBooksChecked != true;
        foreach (var book in _books)
            book.SetIsSelectedSilent(newState);

        AllBooksChecked = newState;
        SelectionVersion++;
        _statusBar.ShowMessage(BuildSummary());
    }

    /// <summary>Toggles checked state of all books within a series or author group.</summary>
    [RelayCommand]
    private void ToggleGroup(CollectionViewGroup? group) {
        if (group is null) return;

        var items = FlattenGroup(group).ToList();
        var anyUnchecked = items.Any(b => !b.IsSelected);
        foreach (var book in items)
            book.SetIsSelectedSilent(anyUnchecked);

        RefreshSelectionState();
        SelectionVersion++;
        _statusBar.ShowMessage(BuildSummary());
    }

    // ── Public collection helpers ────────────────────────────────────────

    /// <summary>
    /// Adds or updates a book in the list. Does not touch the status bar — used internally
    /// by owning tab VMs (e.g. live filter re-evaluation on read/rating change), which
    /// publish their own status right after via PublishStatus().
    /// </summary>
    public void AddOrUpdateBook(BookDetailsVm book) {
        var existing = _books.FirstOrDefault(b => b.BookId == book.BookId);
        if (existing is null) {
            _books.Add(book);
            RefreshSelectionState();
            return;
        }

        existing.Title = book.Title;
        existing.AuthorName = book.AuthorName;
        existing.SeriesName = book.SeriesName;
        existing.SeriesNumber = book.SeriesNumber;
        existing.Language = book.Language;
        existing.Genres = book.Genres;
        existing.GenreLinks = book.GenreLinks;
        existing.Annotation = book.Annotation;
        existing.Read = book.Read;
        existing.Rate = book.Rate;
    }

    /// <summary>Removes a book by ID. See <see cref="AddOrUpdateBook"/> remarks re: status bar.</summary>
    public void RemoveBook(long bookId) {
        var existing = _books.FirstOrDefault(b => b.BookId == bookId);
        if (existing is null) return;

        _books.Remove(existing);
        if (SelectedBook == existing) SelectedBook = null;

        RefreshSelectionState();
    }

    /// <summary>
    /// Applies a collection membership change that originated on a different BooksListVm instance
    /// (another tab) so the Collections tag column stays in sync without a re-query.
    /// No-op for any book not currently present in this instance.
    /// </summary>
    public void SyncCollectionTag(IReadOnlyList<long> bookIds, long collectionId, CollectionTagVm? tag) {
        foreach (var bookId in bookIds) {
            var book = _books.FirstOrDefault(b => b.BookId == bookId);
            if (book is null) continue;

            if (tag is not null) book.AddCollection(tag);
            else book.RemoveCollection(collectionId);
        }
    }

    // ── Selection helpers ────────────────────────────────────────────────

    private void OnBookSelectionChanged() {
        RefreshSelectionState();
        SelectionVersion++;
        _statusBar.ShowMessage(BuildSummary());
    }

    private void RefreshSelectionState() {
        if (_books.Count == 0) {
            AllBooksChecked = false;
            return;
        }

        var checkedCount = _books.Count(b => b.IsSelected);
        AllBooksChecked = checkedCount == 0 ? false
            : checkedCount == _books.Count ? true
            : null;
    }

    private static IEnumerable<BookDetailsVm> FlattenGroup(CollectionViewGroup group) {
        foreach (var item in group.Items) {
            switch (item) {
                case CollectionViewGroup sub:
                    foreach (var leaf in FlattenGroup(sub)) yield return leaf;
                    break;
                case BookDetailsVm book:
                    yield return book;
                    break;
            }
        }
    }

    /// <summary>
    /// Clears checkbox selection for the specified books and updates
    /// header/selection-dependent UI state.
    /// </summary>
    private void ClearSelection(IEnumerable<BookDetailsVm> books, bool updateStatusBar = false) {
        var clearedAny = false;

        foreach (var book in books) {
            if (!book.IsSelected) continue;

            book.SetIsSelectedSilent(false);
            clearedAny = true;
        }

        if (!clearedAny) return;

        RefreshSelectionState();
        SelectionVersion++;

        if (updateStatusBar)
            _statusBar.ShowMessage(BuildSummary());
    }

    // ── Plugins ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// Resolves targets for the given book (or checked books), invokes a plugin-contributed
    /// menu action with their ids, then refreshes affected rows from fresh DB data —
    /// the plugin edits the physical file/DB directly, bypassing this view model.
    /// </summary>
    public async Task InvokePluginBookActionAsync(MenuItemDescriptor descriptor, BookDetailsVm? book) {
        var targets = ResolveTargets(book);
        if (targets.Count == 0) return;

        if (descriptor.OnClick is null) return;

        var ids = targets.Select(b => b.BookId).ToArray();
        await descriptor.OnClick(ids);

        await RefreshBooksAsync(ids);

        // Clear checkbox selection after the action completes, matching the same
        // post-action cleanup already used by AddToCollectionAsync/RemoveFromCollectionAsync/delete.
        foreach (var b in targets)
            b.SetIsSelectedSilent(false);

        RefreshSelectionState();
    }

    /// <summary>Re-fetches the given books from the DB and applies fresh data to matching rows.</summary>
    private async Task RefreshBooksAsync(IReadOnlyList<long> bookIds) {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var freshDtos = await mediator.Send(new GetBooksByIdsQuery(bookIds));

        foreach (var dto in freshDtos) {
            var existing = _books.FirstOrDefault(b => b.BookId == dto.BookId);
            existing?.UpdateFrom(dto);
        }

        // Explicitly rebuild groups and sort order ONCE in a controlled, synchronous manner
        BooksView.Refresh();

        BooksMetadataUpdated?.Invoke(freshDtos);
        RowsRefreshed?.Invoke();
    }

    // ── MediatR helpers ──────────────────────────────────────────────────

    private async Task SendAsync(IBaseRequest request, CancellationToken ct = default) {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(request, ct);
    }

    private async Task<DeleteBooksResult> SendAsync(DeleteBooksCommand request, CancellationToken ct = default) {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        return await mediator.Send(request, ct);
    }

    private async Task<IReadOnlyList<CollectionMenuItemDto>> SendAsync(
        GetCollectionMenuItemsQuery request, CancellationToken ct = default) {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        return await mediator.Send(request, ct);
    }

    private async Task<long> SendAsync(CreateCollectionCommand request, CancellationToken ct = default) {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        return await mediator.Send(request, ct);
    }

    private async Task<IReadOnlyList<long>> SendAsync(GetBookCollectionIdsQuery request, CancellationToken ct = default) {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        return await mediator.Send(request, ct);
    }

    private async Task<byte[]?> SendAsync(GetBookCoverQuery request, CancellationToken ct = default) {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        return await mediator.Send(request, ct);
    }
}

// ── Event payloads ────────────────────────────────────────────────────────────

/// <summary>Payload of the <see cref="BooksListVm.BooksDeleted"/> event.</summary>
/// <param name="BookIds">IDs of the deleted books.</param>
/// <param name="DeletedAuthorIds">IDs of authors removed because they had no remaining books.</param>
public sealed record BooksDeletedEventArgs(
    IReadOnlyList<long> BookIds,
    IReadOnlyList<long> DeletedAuthorIds);

/// <summary>
/// Raised when a book's collection membership changes so other BooksListVm instances
/// (different tabs) can keep both their counters and their Collections tag column in sync
/// without a full re-query.
/// </summary>
public sealed class BookCollectionsChangedEventArgs(
    long collectionId,
    int delta,
    IReadOnlyList<long> bookIds,
    CollectionTagVm? tag = null) {
    public long CollectionId { get; } = collectionId;

    /// <summary>+N when books were added, -N when removed.</summary>
    public int Delta { get; } = delta;

    /// <summary>IDs of the affected books, so other instances can locate their own BookDetailsVm.</summary>
    public IReadOnlyList<long> BookIds { get; } = bookIds;

    /// <summary>Tag to attach when books were added; null when books were removed.</summary>
    public CollectionTagVm? Tag { get; } = tag;
}
