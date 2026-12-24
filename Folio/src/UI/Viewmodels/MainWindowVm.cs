// src/UI/ViewModels/MainWindowVm.cs

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Folio.Application.Authors.Commands.DeleteAuthor;
using Folio.Application.Authors.Commands.MergeAuthors;
using Folio.Application.Authors.Commands.RenameAuthor;
using Folio.Application.Authors.Commands.SetAuthorRating;
using Folio.Application.Authors.Queries.GetAllAuthors;
using Folio.Application.Authors.Queries.GetAuthorDeletionInfo;
using Folio.Application.Books.Queries.GetBookCount;
using Folio.Application.Books.Queries.GetBooksByAuthor;
using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;
using Folio.Core.Settings;
using Folio.PluginApi;
using Folio.Plugins;
using Folio.UI.Controls;
using Folio.UI.Services;
using Folio.UI.Views;
using Folio.UI.Views.Genres;
using Folio.UI.Views.Settings;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.UI.ViewModels;

public sealed partial class MainWindowVm : ObservableObject {
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly Func<ImportWindow> _importWindowFactory;
    private readonly Func<SettingsWindow> _settingsWindowFactory;
    private readonly IStatusBarService _statusBar;
    private readonly ISettingsService _settingsService;
    private readonly AppSettings _settings;
    private readonly PluginMenuRegistry _menuRegistry;
    private readonly ILibrarySwitchService _librarySwitchService;
    private readonly ILibraryRegistryService _libraryRegistry;
    private readonly ICurrentLibraryContext _currentLibrary;
    private readonly Func<GenreMappingWindow> _genreMappingWindowFactory;
    private readonly INamingRulesWindowService _namingRulesWindow;
    private readonly INewAuthorsTracker _newAuthors;

    // Plugins may report a library change once per item (e.g. one deleted book at a time);
    // a short debounce turns such a burst into a single refresh.
    private static readonly TimeSpan LibraryChangedDebounce = TimeSpan.FromMilliseconds(300);
    private CancellationTokenSource? _libraryChangedDebounce;

    // ── Authors ───────────────────────────────────────────────────────────

    private readonly ObservableCollection<AuthorListItemVm> _authors = [];

    public ICollectionView AuthorsView { get; }

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasAuthorFilter))]
    private string _authorFilter = string.Empty;

    /// <summary>Whether the authors text filter limits the library view.</summary>
    public bool HasAuthorFilter => !string.IsNullOrWhiteSpace(AuthorFilter);

    partial void OnAuthorFilterChanged(string value) {
        RememberAuthorFilter(value);
        AuthorsView.Refresh();
        _filtersTabInitialized = false; // counters and books depend on the author scope
    }

    [ObservableProperty] private AuthorListItemVm? _selectedAuthor;

    /// <summary>Resets the previous author's books (and the selected book) before loading the new author's list.</summary>
    partial void OnSelectedAuthorChanged(AuthorListItemVm? value) {
        AuthorBooks.Clear();
        _ = LoadAuthorBooksAsync(value);
    }

    // ── Books (Authors tab) ───────────────────────────────────────────────

    public BooksListVm AuthorBooks { get; }

    [ObservableProperty] private double _authorsSplitterWidth;

    // ── Status bar ────────────────────────────────────────────────────────

    public IStatusBarService StatusBar => _statusBar;

    // ── Window layout ─────────────────────────────────────────────────────

    public WindowLayoutSettings WindowLayout => _settings.WindowLayout;

    // ── Tabs ──────────────────────────────────────────────────────────────

    public FiltersTabVm FiltersTab { get; }
    public CollectionsTabVm CollectionsTab { get; }

    /// <summary>Raised when the user clicks a genre link in the details panel; carries the genre text.</summary>
    public event Action<string>? GenreFilterRequested;

    /// <summary>Raised when plugins add or remove main-menu entries, so the view can rebuild the Plugins menu.</summary>
    public event Action? PluginMainMenuChanged;

    [ObservableProperty] private int _selectedTabIndex;

    private bool _filtersTabInitialized;
    private bool _collectionsTabInitialized;

    /// <summary>Application-scoped context menu items contributed by plugins (e.g. "Converter Settings...").</summary>
    public IReadOnlyList<MenuItemDescriptor> PluginMainMenuItems => _menuRegistry.MainMenuItems;

    // ── Libraries (multi-library hot-swap) ──────────────────────────────

    private const string NoLibraryMessage = "No active library. Create one with the New menu item.";

    /// <summary>Whether a library is active; false on the first run until the user creates one.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ImportBooksCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenGenreMappingCommand))]
    [NotifyCanExecuteChangedFor(nameof(RenameLibraryCommand))]
    private bool _hasLibrary;

    /// <summary>
    /// Known library files available to open, excluding the currently active one.
    /// Rebuilt after every successful library switch — see RefreshRecentLibraries.
    /// </summary>
    public ObservableCollection<RecentLibraryItemVm> RecentLibraries { get; } = [];

    partial void OnSelectedTabIndexChanged(int value) {
        // Without a library the tabs have nothing to load.
        if (!HasLibrary) {
            _statusBar.ShowMessage(NoLibraryMessage);
            return;
        }

        switch (value) {
            case 0:
                PublishAuthorsStatus();
                break;

            case 1:
                if (!_filtersTabInitialized) _ = EnsureFiltersTabInitializedAsync();
                else FiltersTab.PublishStatus();
                break;

            case 2:
                if (!_collectionsTabInitialized)
                    _ = Task.Run(async () => {
                        await CollectionsTab.InitializeAsync();
                        _collectionsTabInitialized = true;
                    });
                else
                    CollectionsTab.PublishStatus();
                break;
        }
    }

    /// <summary>Initializes the filters tab once; shared by tab activation and genre-link navigation.</summary>
    private async Task EnsureFiltersTabInitializedAsync() {
        if (_filtersTabInitialized) return;

        await FiltersTab.InitializeAsync();
        _filtersTabInitialized = true;
    }

    // ── Constructor ──────────────────────────────────────────────────────

    public MainWindowVm(
        IServiceScopeFactory scopeFactory,
        Func<ImportWindow> importWindowFactory,
        Func<SettingsWindow> settingsWindowFactory,
        Func<GenreMappingWindow> genreMappingWindowFactory,
        INamingRulesWindowService namingRulesWindow,
        IStatusBarService statusBar,
        ISettingsService settingsService,
        AppSettings settings,
        FiltersTabVm filtersTab,
        CollectionsTabVm collectionsTab,
        BooksListVm authorBooks,
        PluginMenuRegistry menuRegistry,
        ILibrarySwitchService librarySwitchService,
        ILibraryRegistryService libraryRegistry,
        ICurrentLibraryContext currentLibrary,
        INewAuthorsTracker newAuthors) {
        _scopeFactory = scopeFactory;
        _importWindowFactory = importWindowFactory;
        _settingsWindowFactory = settingsWindowFactory;
        _statusBar = statusBar;
        _settingsService = settingsService;
        _settings = settings;
        FiltersTab = filtersTab;
        CollectionsTab = collectionsTab;
        AuthorBooks = authorBooks;
        _menuRegistry = menuRegistry;
        _librarySwitchService = librarySwitchService;
        _libraryRegistry = libraryRegistry;
        _currentLibrary = currentLibrary;
        _hasLibrary = currentLibrary.HasLibrary;
        _genreMappingWindowFactory = genreMappingWindowFactory;
        _namingRulesWindow = namingRulesWindow;
        _newAuthors = newAuthors;
        _authorsSplitterWidth = settings.WindowLayout.AuthorsSplitterWidth;
        _menuRegistry.MainMenuChanged += () => PluginMainMenuChanged?.Invoke();

        AuthorsView = CollectionViewSource.GetDefaultView(_authors);
        RatingFilters = [.. RatingPresentations.Author.Spectrum
            .Select(entry => new AuthorRatingFilterItemVm(entry, () => AuthorsView.Refresh()))];
        AuthorsView.Filter = o =>
            o is AuthorListItemVm a && MatchesNameFilter(a) && IsRatingVisible(a.Rating);

        FiltersTab.AuthorScope = GetAuthorScope;

        AuthorBooks.BooksDeleted += OnAuthorBooksDeleted;

        FiltersTab.Books.BooksDeleted += args => OnBooksDeletedElsewhere(args, FiltersTab.Books);
        CollectionsTab.Books.BooksDeleted += args => OnBooksDeletedElsewhere(args, CollectionsTab.Books);

        AuthorBooks.CollectionMembershipChanged += args => {
            CollectionsTab.HandleCollectionMembershipChanged(args, AuthorBooks);
            FiltersTab.Books.SyncCollectionTag(args.BookIds, args.CollectionId, args.Tag);
            CollectionsTab.Books.SyncCollectionTag(args.BookIds, args.CollectionId, args.Tag);
        };
        FiltersTab.Books.CollectionMembershipChanged += args => {
            CollectionsTab.HandleCollectionMembershipChanged(args, FiltersTab.Books);
            AuthorBooks.SyncCollectionTag(args.BookIds, args.CollectionId, args.Tag);
            CollectionsTab.Books.SyncCollectionTag(args.BookIds, args.CollectionId, args.Tag);
        };
        CollectionsTab.Books.CollectionMembershipChanged += args => {
            CollectionsTab.HandleCollectionMembershipChanged(args, CollectionsTab.Books);
            AuthorBooks.SyncCollectionTag(args.BookIds, args.CollectionId, args.Tag);
            FiltersTab.Books.SyncCollectionTag(args.BookIds, args.CollectionId, args.Tag);
        };

        AuthorBooks.CollectionCreated += async () => await RefreshCollectionsTabAsync();
        FiltersTab.Books.CollectionCreated += async () => await RefreshCollectionsTabAsync();
        CollectionsTab.Books.CollectionCreated += async () => await RefreshCollectionsTabAsync();

        AuthorBooks.GenreFilterRequested += genre => _ = ShowGenreInFiltersTabAsync(genre, AuthorBooks);
        FiltersTab.Books.GenreFilterRequested += genre => _ = ShowGenreInFiltersTabAsync(genre, FiltersTab.Books);
        CollectionsTab.Books.GenreFilterRequested += genre => _ = ShowGenreInFiltersTabAsync(genre, CollectionsTab.Books);

        // ── Plugins  ─────────────────────────────────────────────────────
        AuthorBooks.BooksMetadataUpdated += dtos => SyncMetadataToOtherTabs(dtos, AuthorBooks);
        FiltersTab.Books.BooksMetadataUpdated += dtos => SyncMetadataToOtherTabs(dtos, FiltersTab.Books);
        CollectionsTab.Books.BooksMetadataUpdated += dtos => SyncMetadataToOtherTabs(dtos, CollectionsTab.Books);

        // A plugin changed the library behind this window's back (e.g. File Organizer deleted books).
        WeakReferenceMessenger.Default.Register<MainWindowVm, LibraryChangedMessage>(this, static (vm, _) =>
            System.Windows.Application.Current.Dispatcher.InvokeAsync(vm.OnLibraryChangedAsync));

        RefreshRecentLibraries();
    }

    /// <summary>
    /// Handles a genre-link click from any tab. A click made on the filters tab itself keeps the other
    /// filters and replaces only the genre; a click from another tab starts a fresh filter set.
    /// </summary>
    private async Task ShowGenreInFiltersTabAsync(string genre, BooksListVm source) {
        try {
            // Initialize first: the genre tree is built during initialization.
            await EnsureFiltersTabInitializedAsync();

            if (source != FiltersTab.Books)
                FiltersTab.ResetFilters();

            SelectedTabIndex = 1;
            await FiltersTab.SelectGenreAsync(genre);
        } catch (Exception ex) {
            _statusBar.ShowMessage($"Failed to apply genre filter: {ex.Message}", StatusSeverity.Error);
        }
    }

    private bool MatchesNameFilter(AuthorListItemVm author) =>
        string.IsNullOrWhiteSpace(AuthorFilter) ||
        author.Name.StartsWith(AuthorFilter, StringComparison.OrdinalIgnoreCase);

    /// <summary>Ids of the authors matching the text filter, or null when the filter is empty.</summary>
    private IReadOnlyList<long>? GetAuthorScope() =>
        string.IsNullOrWhiteSpace(AuthorFilter)
            ? null
            : _authors.Where(MatchesNameFilter).Select(a => a.AuthorId).ToList();

    // ── Commands ─────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task LoadAuthorsAsync(CancellationToken ct = default) {
        AuthorFilter = RestoreAuthorFilter();

        if (!HasLibrary) {
            SelectedAuthor = null;
            _authors.Clear();
            _statusBar.SetCurrentLibraryName(null);
            _statusBar.SetLibraryBookCount(0);
            PublishAuthorsStatus();
            return;
        }

        _statusBar.ReportProgress("Loading authors...");

        var previouslySelectedId = SelectedAuthor?.AuthorId;
        SelectedAuthor = null;

        var authorsFromDb = await SendAsync(new GetAllAuthorsQuery(), ct);
        _authors.Clear();
        foreach (var a in authorsFromDb)
            _authors.Add(new AuthorListItemVm(
                a.AuthorId, a.FirstName, a.LastName, a.MiddleName, a.BookCount, _newAuthors.Contains(a.AuthorId), a.Rating));

        if (previouslySelectedId is not null)
            SelectedAuthor = _authors.FirstOrDefault(a => a.AuthorId == previouslySelectedId);

        var totalBooks = await SendAsync(new GetBookCountQuery(), ct);
        _statusBar.SetCurrentLibraryName(GetCurrentLibraryDisplayName());
        _statusBar.SetLibraryBookCount(totalBooks);

        _statusBar.CompleteProgress();
        PublishAuthorsStatus();
    }

    private string? GetCurrentLibraryDisplayName() =>
        _libraryRegistry.CurrentLibraryPath is { } path ? Path.GetFileNameWithoutExtension(path) : null;

    [RelayCommand(CanExecute = nameof(HasLibrary))]
    private async Task ImportBooksAsync(CancellationToken ct = default) {
        var window = _importWindowFactory();
        window.Owner = System.Windows.Application.Current.MainWindow;
        window.ShowDialog();

        await RefreshAfterLibraryChangeAsync(ct);
    }

    [RelayCommand]
    private async Task CreateLibraryAsync(CancellationToken ct = default) {
        var path = LibraryNameWindow.ShowDialogFor(System.Windows.Application.Current.MainWindow!);
        if (path is null) return;

        Directory.CreateDirectory(LibraryPaths.LibrariesFolder);
        await SwitchLibraryAsync(path, ct);
    }

    /// <summary>
    /// Opens a library selected from the recent-files submenu. If the file has since
    /// disappeared from disk, drops it from the registry and reports it — rather than
    /// silently creating a new, empty library at that path (which SwitchLibraryAsync's
    /// underlying migration step cannot distinguish from a genuinely new file).
    /// </summary>
    [RelayCommand]
    private async Task OpenRecentLibraryAsync(string path, CancellationToken ct = default) {
        if (!File.Exists(path)) {
            await _libraryRegistry.ForgetAsync(path, ct);
            RefreshRecentLibraries();
            _statusBar.ShowMessage($"Library not found, removed from recent list: {Path.GetFileName(path)}", StatusSeverity.Warning);
            return;
        }

        await SwitchLibraryAsync(path, ct);
    }

    [RelayCommand(CanExecute = nameof(HasLibrary))]
    private void OpenGenreMapping() {
        var window = _genreMappingWindowFactory();
        window.Owner = System.Windows.Application.Current.MainWindow;
        window.ShowDialog();
    }

    [RelayCommand]
    private async Task OpenSettingsAsync() {
        var window = _settingsWindowFactory();
        window.Owner = System.Windows.Application.Current.MainWindow;

        if (window.ShowDialog() == true) {
            await _settingsService.SaveAsync(_settings);
            _statusBar.ShowMessage("Settings saved", StatusSeverity.Success);
        }
    }

    [RelayCommand]
    private async Task MergeAuthorsAsync((AuthorListItemVm Source, AuthorListItemVm Target) pair,
        CancellationToken ct = default) {
        var (source, target) = pair;

        var confirmed = ConfirmationDialog.Show(
            System.Windows.Application.Current.MainWindow!,
            "Merge Authors",
            $"Merge \"{source.Name}\" into \"{target.Name}\"?\n\n" +
            $"All {source.BookCount} book(s) will be reassigned, and the author entry will be removed. " +
            "This cannot be undone.",
            confirmText: "Merge",
            severity: DialogSeverity.Danger);

        if (!confirmed) return;

        var result = await SendAsync(new MergeAuthorsCommand(source.AuthorId, target.AuthorId), ct);

        if (SelectedAuthor == source) SelectedAuthor = null;
        _authors.Remove(source);

        target.BookCount += result.MovedBookCount;
        if (SelectedAuthor == target) await LoadAuthorBooksAsync(target);

        var baseMessage = $"Merged \"{source.Name}\" into \"{target.Name}\" ({result.MovedBookCount} book(s) moved)";
        _statusBar.ShowMessage(
            result.FileSyncFailedCount > 0
                ? $"{baseMessage} — {result.FileSyncFailedCount} file(s) not updated, see log"
                : baseMessage,
            StatusSeverity.Warning);
    }

    [RelayCommand]
    private async Task RenameAuthorAsync(AuthorListItemVm? author, CancellationToken ct = default) {
        if (author is null) return;

        var dialogResult = AuthorNameDialog.ShowDialogFor(
            System.Windows.Application.Current.MainWindow!,
            author.FirstName!, author.LastName, author.MiddleName);

        if (dialogResult is null) return;

        var (firstName, lastName, middleName) = dialogResult.Value;

        var progress = new Progress<AuthorRenameProgress>(p =>
            _statusBar.ReportProgress($"Renaming author... ({p.Processed}/{p.Total})", p.Processed * 100.0 / p.Total));

        _statusBar.ReportProgress("Renaming author...");
        var result = await SendAsync(
            new RenameAuthorCommand(author.AuthorId, firstName, lastName, middleName, progress), ct);
        _statusBar.CompleteProgress();

        author.FirstName = firstName;
        author.LastName = lastName;
        author.MiddleName = middleName;
        author.Name = lastName + " " + firstName + (string.IsNullOrWhiteSpace(middleName) ? "" : $" {middleName}");

        if (SelectedAuthor == author) {
            AuthorBooks.Clear();
            await LoadAuthorBooksAsync(author);
        }

        var baseMessage = $"Author renamed to \"{author.Name}\"";
        _statusBar.ShowMessage(
            result.FileSyncFailedCount > 0
                ? $"{baseMessage} — {result.FileSyncFailedCount} file(s) not updated, see log"
                : baseMessage,
            result.FileSyncFailedCount > 0 ? StatusSeverity.Warning : StatusSeverity.Success);
    }

    [RelayCommand]
    private Task DeleteAuthorAsync(AuthorListItemVm? author, CancellationToken ct = default) =>
        ExecuteDeleteAuthorAsync(author, deleteFiles: false, ct);

    [RelayCommand]
    private Task DeleteAuthorWithFilesAsync(AuthorListItemVm? author, CancellationToken ct = default) =>
        ExecuteDeleteAuthorAsync(author, deleteFiles: true, ct);

    /// <summary>Requests that the given genre becomes a filter on the filters tab.</summary>
    [RelayCommand]
    private void FilterByGenre(string? genre) {
        if (!string.IsNullOrWhiteSpace(genre))
            GenreFilterRequested?.Invoke(genre);
    }

    [RelayCommand]
    private async Task OpenNamingRulesAsync() =>
        await _namingRulesWindow.ShowDialogAsync(System.Windows.Application.Current.MainWindow!);

    /// <summary>Sets or clears (null) the rating of the selected author.</summary>
    [RelayCommand]
    private async Task SetSelectedAuthorRatingAsync(AuthorRating? rating, CancellationToken ct = default) {
        if (SelectedAuthor is not { } author) return;

        await SendAsync(new SetAuthorRatingCommand([author.AuthorId], rating), ct);
        author.Rating = rating;

        AuthorsView.Refresh(); // re-apply the rating filter and sort order

        _statusBar.ShowMessage(
            $"\"{author.Name}\": {RatingPresentations.Author.For(rating).Label}", StatusSeverity.Success);
    }

    /// <summary>
    /// Analyzes the co-author cluster, confirms via AuthorDeleteDialog (safe co-authors auto-included,
    /// risky ones opt-in), then deletes the resolved author batch.
    /// </summary>
    private async Task ExecuteDeleteAuthorAsync(AuthorListItemVm? author, bool deleteFiles, CancellationToken ct) {
        if (author is null) return;

        var info = await SendAsync(new GetAuthorDeletionInfoQuery(author.AuthorId), ct);
        if (info is null) return;

        var choice = AuthorDeleteDialog.Show(
            System.Windows.Application.Current.MainWindow!,
            author.Name, info.SoleAuthoredBookCount, deleteFiles,
            info.SafeCoAuthors, info.RiskyCoAuthors);

        if (choice is null) return;

        var authorIds = new List<long> { author.AuthorId };
        authorIds.AddRange(info.SafeCoAuthors.Select(c => c.AuthorId));
        authorIds.AddRange(choice.SelectedRiskyAuthorIds);

        var result = await SendAsync(new DeleteAuthorsCommand(authorIds, deleteFiles), ct);

        foreach (var id in result.DeletedAuthorIds) {
            var removed = _authors.FirstOrDefault(a => a.AuthorId == id);
            if (removed is not null) _authors.Remove(removed);
        }

        var selectionWasDeleted = SelectedAuthor is not null && result.DeletedAuthorIds.Contains(SelectedAuthor.AuthorId);
        if (selectionWasDeleted) SelectedAuthor = null;

        // Remove fully-deleted books from every grid.
        foreach (var listVm in new[] { AuthorBooks, FiltersTab.Books, CollectionsTab.Books })
        foreach (var bookId in result.DeletedBookIds)
            listVm.RemoveBook(bookId);

        // Detached books (co-author removed, book kept) can go stale in the AuthorName column —
        // reload the currently selected author's own pane the same way RenameAuthorAsync does.
        // NOTE: Books/Collections tabs may still show a stale author list for such books until
        // their own next reload — acceptable for now, flag if it becomes annoying in practice.
        if (SelectedAuthor is not null) {
            AuthorBooks.Clear();
            await LoadAuthorBooksAsync(SelectedAuthor);
        }

        _statusBar.AdjustLibraryBookCount(-result.DeletedBookIds.Count);
        _statusBar.ShowMessage(
            $"Deleted {result.DeletedAuthorIds.Count} author(s), {result.DeletedBookIds.Count} book(s).",
            StatusSeverity.Success);
    }

    // ── Events ────────────────────────────────────────────────────────────

    private void OnAuthorBooksDeleted(BooksDeletedEventArgs args) {
        RemoveOrphanedAuthors(args.DeletedAuthorIds);

        if (SelectedAuthor is not null && !args.DeletedAuthorIds.Contains(SelectedAuthor.AuthorId))
            SelectedAuthor.BookCount -= args.BookIds.Count;

        _statusBar.AdjustLibraryBookCount(-args.BookIds.Count);
        RemoveBooksFromOtherTabs(args.BookIds, AuthorBooks);
    }

    private void OnBooksDeletedElsewhere(BooksDeletedEventArgs args, BooksListVm source) {
        RemoveOrphanedAuthors(args.DeletedAuthorIds);
        _statusBar.AdjustLibraryBookCount(-args.BookIds.Count);
        RemoveBooksFromOtherTabs(args.BookIds, source);
    }

    private void RemoveBooksFromOtherTabs(IReadOnlyList<long> bookIds, BooksListVm source) {
        foreach (var listVm in new[] { AuthorBooks, FiltersTab.Books, CollectionsTab.Books }) {
            if (listVm == source) continue;
            foreach (var bookId in bookIds)
                listVm.RemoveBook(bookId);
        }
    }

    private void RemoveOrphanedAuthors(IReadOnlyList<long> authorIds) {
        foreach (var id in authorIds) {
            var author = _authors.FirstOrDefault(a => a.AuthorId == id);
            if (author is not null) _authors.Remove(author);
        }
    }

    public void CaptureWindowGeometry(
        double left, double top, double width, double height, bool isMaximized,
        BookColumnWidths columnWidths) {
        _settings.WindowLayout = new WindowLayoutSettings {
            Left = left,
            Top = top,
            Width = width,
            Height = height,
            IsMaximized = isMaximized,
            AuthorsSplitterWidth = AuthorsSplitterWidth,
            BooksSplitterWidth = FiltersTab.SplitterWidth,
            CollectionsSplitterWidth = CollectionsTab.SplitterWidth,
            DetailsPanelHeight = AuthorBooks.DetailsPanelHeight,
            BookColumns = columnWidths
        };
    }

    // ── Private helpers ───────────────────────────────────────────────────

    private async Task LoadAuthorBooksAsync(AuthorListItemVm? author) {
        if (author is null) {
            AuthorBooks.Clear();
            PublishAuthorsStatus();
            return;
        }

        var dtos = await SendAsync(new GetBooksByAuthorQuery(author.AuthorId));
        AuthorBooks.UpdateBooks(dtos);
        PublishAuthorsStatus();
    }

    private void PublishAuthorsStatus() =>
        _statusBar.ShowMessage(
            !HasLibrary ? NoLibraryMessage
            : SelectedAuthor is null ? "Select an author on the left."
            : $"{SelectedAuthor.Name}: {AuthorBooks.BuildSummary()}");

    private void SyncMetadataToOtherTabs(IReadOnlyList<BookDto> dtos, BooksListVm source) {
        foreach (var listVm in new[] { AuthorBooks, FiltersTab.Books, CollectionsTab.Books }) {
            if (listVm == source) continue;
            foreach (var dto in dtos)
                listVm.AddOrUpdateBook(new BookDetailsVm(dto));
        }
    }

    /// <summary>
    /// Switches to <paramref name="dbFilePath"/>. Shared by CreateLibraryAsync and
    /// OpenRecentLibraryAsync, which differ only in how the path was chosen.
    /// </summary>
    private Task SwitchLibraryAsync(string dbFilePath, CancellationToken ct) =>
        ApplyLibraryChangeAsync("Switching library...", "Failed to switch library", async () => {
            await _librarySwitchService.SwitchToAsync(dbFilePath, ct);
            _newAuthors.Clear(); // highlights belong to the previous library
        }, ct);

    /// <summary>
    /// Runs a change of the active library, reports its outcome via the status bar
    /// and reloads the dependent views on success.
    /// </summary>
    private async Task ApplyLibraryChangeAsync(
        string progressMessage, string failureMessage, Func<Task> change, CancellationToken ct) {
        _statusBar.ReportProgress(progressMessage);

        try {
            await change();
        } catch (Exception ex) {
            _statusBar.CompleteProgress();
            _statusBar.ShowMessage($"{failureMessage}: {ex.Message}", StatusSeverity.Error);
            return;
        }

        _statusBar.CompleteProgress();
        HasLibrary = _currentLibrary.HasLibrary;
        RefreshRecentLibraries();
        await RefreshAfterLibraryChangeAsync(ct);
    }

    /// <summary>
    /// Rebuilds <see cref="RecentLibraries"/> from the registry, excluding the currently
    /// active library — it belongs in the "Create/Open" area, not in its own recent list.
    /// </summary>
    private void RefreshRecentLibraries() {
        RecentLibraries.Clear();
        foreach (var path in _libraryRegistry.RecentLibraries) {
            if (string.Equals(path, _libraryRegistry.CurrentLibraryPath, StringComparison.OrdinalIgnoreCase))
                continue;
            RecentLibraries.Add(new RecentLibraryItemVm(path));
        }
    }

    /// <summary>
    /// Permanently deletes a library file after confirmation. Only reachable for libraries in
    /// RecentLibraries, which already excludes the currently active one — so
    /// ILibrarySwitchService's active-library guard is a defensive backstop here, not the
    /// primary safeguard.
    /// </summary>
    [RelayCommand]
    private async Task DeleteRecentLibraryAsync(string path, CancellationToken ct = default) {
        var displayName = Path.GetFileNameWithoutExtension(path);

        var confirmed = ConfirmationDialog.Show(
            System.Windows.Application.Current.MainWindow!,
            "Delete Library",
            $"Permanently delete \"{displayName}\"?\n\nThe library file will be removed from disk. This cannot be undone.",
            confirmText: "Delete",
            severity: DialogSeverity.Danger);

        if (!confirmed) return;

        try {
            await _librarySwitchService.DeleteLibraryFileAsync(path, ct);
        } catch (Exception ex) {
            _statusBar.ShowMessage($"Failed to delete library: {ex.Message}", StatusSeverity.Error);
            return;
        }

        await _libraryRegistry.ForgetAsync(path, ct);
        RefreshRecentLibraries();
        _statusBar.ShowMessage($"Deleted library \"{displayName}\".", StatusSeverity.Success);
    }

    /// <summary>
    /// Reloads every view that depends on the active library: the authors list always,
    /// plus whichever tab is currently selected. Both tab-initialized flags are invalidated
    /// unconditionally — leaving a stale "true" on the non-visible tab would make
    /// OnSelectedTabIndexChanged call PublishStatus() (stale/empty data) instead of
    /// re-initializing when the user later switches to it.
    /// </summary>
    private async Task RefreshAfterLibraryChangeAsync(CancellationToken ct) {
        _statusBar.Reset();
        await LoadAuthorsAsync(ct);

        _filtersTabInitialized = false;
        _collectionsTabInitialized = false;

        // Nothing more to load without a library; the authors list already shows the empty state.
        if (!HasLibrary) return;

        if (SelectedTabIndex == 1) {
            await FiltersTab.InitializeAsync(ct);
            _filtersTabInitialized = true;
        } else if (SelectedTabIndex == 2) {
            await CollectionsTab.InitializeAsync(ct);
            _collectionsTabInitialized = true;
        }
    }

    /// <summary>
    /// Reloads every view after a plugin changed the library behind the UI's back. A burst of
    /// notifications is coalesced into one refresh: each new one restarts the debounce delay.
    /// </summary>
    private async Task OnLibraryChangedAsync() {
        _libraryChangedDebounce?.Cancel();
        var debounce = _libraryChangedDebounce = new CancellationTokenSource();

        try {
            await Task.Delay(LibraryChangedDebounce, debounce.Token);
            await RefreshAfterLibraryChangeAsync(CancellationToken.None);
        } catch (OperationCanceledException) {
            // A newer notification superseded this one.
        } catch (Exception ex) {
            _statusBar.CompleteProgress();
            _statusBar.ShowMessage($"Failed to refresh after a plugin change: {ex.Message}", StatusSeverity.Error);
        }
    }

    /// <summary>
    /// Refreshes the Collections tab's list after a new collection is created from any tab.
    /// </summary>
    private async Task RefreshCollectionsTabAsync() {
        if (!_collectionsTabInitialized) return;

        await Task.Run(async () => {
            await CollectionsTab.InitializeAsync();
        });
    }

    // ── Authors: rating filter and sorting ────────────────────────────────

    /// <summary>Rating toggles shown under the authors text filter (best state first).</summary>
    public IReadOnlyList<AuthorRatingFilterItemVm> RatingFilters { get; }

    private bool IsRatingVisible(AuthorRating? rating) =>
        RatingFilters.Single(f => f.Entry.Rating == rating).IsChecked;

    /// <summary>Sort property and first-click direction per column key (see GridViewColumnSort.Key in the XAML).</summary>
    private static readonly Dictionary<string, (string Property, ListSortDirection FirstDirection)> AuthorSortColumns = new() {
        ["Name"] = (nameof(AuthorListItemVm.Name), ListSortDirection.Ascending),
        ["Rating"] = (nameof(AuthorListItemVm.RatingSortKey), ListSortDirection.Descending),
        ["Books"] = (nameof(AuthorListItemVm.BookCount), ListSortDirection.Descending)
    };

    private string? _authorSortKey;
    private ListSortDirection _authorSortDirection;

    /// <summary>Sorts the authors list by a column; clicking the same column again reverses the direction.</summary>
    [RelayCommand]
    private void SortAuthors(string? key) {
        if (key is null || !AuthorSortColumns.TryGetValue(key, out var column)) return;

        _authorSortDirection = _authorSortKey == key
            ? _authorSortDirection == ListSortDirection.Ascending ? ListSortDirection.Descending : ListSortDirection.Ascending
            : column.FirstDirection;
        _authorSortKey = key;

        AuthorsView.SortDescriptions.Clear();
        AuthorsView.SortDescriptions.Add(new SortDescription(column.Property, _authorSortDirection));
        if (column.Property != nameof(AuthorListItemVm.Name))
            AuthorsView.SortDescriptions.Add(new SortDescription(nameof(AuthorListItemVm.Name), ListSortDirection.Ascending));
    }

    /// <summary>Returns the saved filter of the active library, or an empty string.</summary>
    private string RestoreAuthorFilter() =>
        _libraryRegistry.CurrentLibraryPath is { } path
            ? _settings.AuthorFilterByLibrary.GetValueOrDefault(path, string.Empty)
            : string.Empty;

    /// <summary>Stores the filter of the active library in memory; it is persisted with the settings.</summary>
    private void RememberAuthorFilter(string filter) {
        if (_libraryRegistry.CurrentLibraryPath is not { } path) return;

        if (string.IsNullOrWhiteSpace(filter))
            _settings.AuthorFilterByLibrary.Remove(path);
        else
            _settings.AuthorFilterByLibrary[path] = filter;
    }

    /// <summary>Resets the authors filter and reloads the filters tab for the whole library.</summary>
    [RelayCommand]
    private async Task ClearAuthorFilterAsync() {
        AuthorFilter = string.Empty; // also forgets the saved value and invalidates the tab
        await EnsureFiltersTabInitializedAsync();
    }

    /// <summary>
    /// Renames the active library. Disabled when no library is active.
    /// </summary>
    [RelayCommand(CanExecute = nameof(HasLibrary))]
    private async Task RenameLibraryAsync(CancellationToken ct = default) {
        if (_libraryRegistry.CurrentLibraryPath is not { } currentPath) return;

        var newPath = LibraryNameWindow.ShowDialogFor(System.Windows.Application.Current.MainWindow!, currentPath);
        if (newPath is null) return;

        await ApplyLibraryChangeAsync("Renaming library...", "Failed to rename library",
            () => _librarySwitchService.RenameCurrentAsync(newPath, ct), ct);
    }

    // ── MediatR helpers ──────────────────────────────────────────────────

    /// <summary>
    /// Sends a request through a fresh DI scope. MainWindowVm is resolved once, directly
    /// from the root container, at app startup — holding IMediator as a field would keep
    /// resolving Scoped dependencies (IUnitOfWork, LibraryDbContext) from that same root
    /// "scope" for the app's entire lifetime, so EF Core's change tracker would keep
    /// serving stale, already-tracked entities forever and hide any DB change made
    /// elsewhere (e.g. a plugin writing through its own properly-scoped call).
    /// </summary>
    private async Task<T> SendAsync<T>(IRequest<T> request, CancellationToken ct = default) {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        return await mediator.Send(request, ct);
    }
}
