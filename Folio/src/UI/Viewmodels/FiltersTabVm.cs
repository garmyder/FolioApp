// src/UI/ViewModels/FiltersTabVm.cs

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Application.Books.Queries.GetFilteredBooks;
using Folio.Application.Books.Queries.GetFilterOptions;
using Folio.Contracts;
using Folio.Contracts.DTOs;
using Folio.Core.Settings;
using Folio.UI.Services;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.UI.ViewModels;

/// <summary>
/// ViewModel for the Books tab.
/// Owns language, genre, reading status, and rating filters,
/// and delegates book list management to <see cref="BooksListVm"/>.
/// </summary>
public sealed partial class FiltersTabVm : ObservableObject {
    private const string UnrecognizedCode = "__unrecognized__";
    private const string UnrecognizedDisplayName = "Unrecognized";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IStatusBarService _statusBar;
    private CancellationTokenSource? _filterCts;
    private bool HasActiveFilters =>
        SelectedLanguage is not null || SelectedReading is not null ||
        SelectedRating is not null || SelectedGenre is not null;

    // ── Filter trees & lists ──────────────────────────────────────────────

    public ObservableCollection<LanguageNodeVm> Languages { get; } = [];
    public ObservableCollection<ReadingNodeVm> ReadingStatuses { get; } = [];
    public ObservableCollection<RatingNodeVm> Ratings { get; } = [];
    public ObservableCollection<GenreNodeVm> GenreTreeRoot { get; } = [];

    /// <summary>Supplies the author ids that limit this tab; a null result means the whole library.</summary>
    public Func<IReadOnlyList<long>?> AuthorScope { get; set; } = static () => null;

    private readonly List<GenreNodeVm> _allGenreNodes = [];

    [ObservableProperty] private LanguageNodeVm? _selectedLanguage;
    [ObservableProperty] private ReadingNodeVm? _selectedReading;
    [ObservableProperty] private RatingNodeVm? _selectedRating;
    [ObservableProperty] private GenreNodeVm? _selectedGenre;
    [ObservableProperty] private bool _hideEmptyGenres;

    // ── Books list ────────────────────────────────────────────────────────

    public BooksListVm Books { get; }

    /// <summary>Width of the left (filters) column. Bound TwoWay to the ColumnDefinition.</summary>
    [ObservableProperty] private double _splitterWidth;

    // ── Tab-local status (drives placeholder/spinner inside the tab) ──────

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ShowPlaceholder))]
    private bool _isBusy;

    [ObservableProperty] private string _statusText = "Ready";
    [ObservableProperty] private int _totalCount;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ShowPlaceholder))]
    private bool _hasResults;

    public bool ShowPlaceholder => !IsBusy && !HasResults;

    // ── Constructor ───────────────────────────────────────────────────────

    public FiltersTabVm(IServiceScopeFactory scopeFactory, BooksListVm books,
        AppSettings settings, IStatusBarService statusBar) {
        _scopeFactory = scopeFactory;
        _statusBar = statusBar;
        Books = books;
        _splitterWidth = settings.WindowLayout.BooksSplitterWidth;

        Books.BooksDeleted += OnBooksDeleted;
        Books.BookReadingStatusChanged += OnBookReadingStatusChanged;
        Books.BookRatingChanged += OnBookRatingChanged;
    }

    // ── Initialization ────────────────────────────────────────────────────

    [RelayCommand]
    public async Task InitializeAsync(CancellationToken ct = default) {
        IsBusy = true;
        StatusText = "Loading filters...";
        // No _statusBar.ReportProgress() here — same reasoning as ApplyFiltersAsync:
        // the tab's own overlay is the busy indicator while this tab is visible.
        try {
            var options = await SendAsync(new GetFilterOptionsQuery(AuthorIds: AuthorScope()), ct);

            RebuildLanguages(options.Languages);
            RebuildReadingStatuses(options.ReadingCounters);
            RebuildRatings(options.RatingCounters);
            RebuildGenreTree(options.Genres);

            if (HasActiveFilters) {
                await ApplyFiltersAsync();
                return;
            }

            System.Windows.Application.Current.Dispatcher.Invoke(() => Books.Clear());

            HasResults = false;
            TotalCount = 0;
            StatusText = "Select filters on the left to browse books.";
        } finally {
            IsBusy = false;
            PublishStatus();
        }
    }

    /// <summary>
    /// Pushes this tab's current state to the shared status bar.
    /// Called both after data changes within the tab and whenever the tab becomes active
    /// (see <see cref="MainWindowVm.OnSelectedTabIndexChanged(int)"/>) so switching back to an
    /// already-loaded tab always reflects its real, current state.
    /// </summary>
    public void PublishStatus() {
        if (IsBusy) {
            _statusBar.ReportProgress(StatusText);
            return;
        }

        _statusBar.ShowMessage(HasResults ? Books.BuildSummary() : StatusText);
    }

    // ── Filter selection & clearing ───────────────────────────────────────

    [RelayCommand]
    private async Task SelectLanguage(LanguageNodeVm? node) {
        if (node is null) return;
        var previous = SelectedLanguage;
        SelectedLanguage = node == previous ? null : node;

        if (previous is not null) previous.IsSelected = false;
        if (SelectedLanguage is not null) SelectedLanguage.IsSelected = true;

        await ApplyFiltersAsync();
    }

    [RelayCommand]
    private async Task ClearLanguage() {
        if (SelectedLanguage is null) return;
        SelectedLanguage.IsSelected = false;
        SelectedLanguage = null;
        await ApplyFiltersAsync();
    }

    [RelayCommand]
    private async Task SelectReading(ReadingNodeVm? node) {
        if (node is null) return;
        var previous = SelectedReading;
        SelectedReading = node == previous ? null : node;

        if (previous is not null) previous.IsSelected = false;
        if (SelectedReading is not null) SelectedReading.IsSelected = true;

        await ApplyFiltersAsync();
    }

    [RelayCommand]
    private async Task ClearReading(CancellationToken ct = default) {
        if (SelectedReading is null) return;
        SelectedReading.IsSelected = false;
        SelectedReading = null;
        await ApplyFiltersAsync(ct);
    }

    [RelayCommand]
    private async Task SelectRating(RatingNodeVm? node) {
        if (node is null) return;
        var previous = SelectedRating;
        SelectedRating = node == previous ? null : node;

        if (previous is not null) previous.IsSelected = false;
        if (SelectedRating is not null) SelectedRating.IsSelected = true;

        await ApplyFiltersAsync();
    }

    [RelayCommand]
    private async Task ClearRating() {
        if (SelectedRating is null) return;
        SelectedRating.IsSelected = false;
        SelectedRating = null;
        await ApplyFiltersAsync();
    }

    [RelayCommand]
    private async Task SelectGenre(GenreNodeVm? node) {
        if (node is null || !node.IsSelectable) return;
        var previous = SelectedGenre;
        SelectedGenre = node == previous ? null : node;

        if (previous is not null) previous.IsSelected = false;
        if (SelectedGenre is not null) SelectedGenre.IsSelected = true;

        await ApplyFiltersAsync();
    }

    [RelayCommand]
    private async Task ClearGenre() {
        if (SelectedGenre is null) return;
        SelectedGenre.IsSelected = false;
        SelectedGenre = null;
        await ApplyFiltersAsync();
    }

    partial void OnHideEmptyGenresChanged(bool value) => ApplyGenreVisibilityFilter();

    // ── Filtering execution ───────────────────────────────────────────────

    private async Task ApplyFiltersAsync(CancellationToken _ = default) {
        _filterCts?.Cancel();
        _filterCts?.Dispose();
        var cts = _filterCts = new CancellationTokenSource();
        var ct = cts.Token;

        IsBusy = true;
        StatusText = "Filtering...";
        // No _statusBar.ReportProgress() here — the tab's own overlay is the sole
        // busy indicator while this tab is active; the top status bar only shows
        // it via PublishStatus() when the user switches away mid-operation.
        var hadError = false;
        try {
            var languages = SelectedLanguage is not null ? [SelectedLanguage.Code] : (IReadOnlyList<string>)[];
            var genres = SelectedGenre is not null ? [SelectedGenre.Code] : (IReadOnlyList<string>)[];

            var query = new GetFilteredBooksQuery(
                Languages: languages,
                Genres: genres,
                IncludeSubgenres: true,
                ReadingStatus: SelectedReading?.Code,
                RatingCode: SelectedRating?.Code,
                AuthorIds: AuthorScope());

            var dtos = await SendAsync(query, ct);
            Books.UpdateBooks(dtos);
            TotalCount = dtos.Count;
            HasResults = dtos.Count > 0;

            StatusText = HasResults
                ? $"{TotalCount} books found."
                : "No books match the selected filters.";
        } catch (OperationCanceledException) when (ct.IsCancellationRequested) {
            return;
        } catch (Exception ex) {
            StatusText = $"Error: {ex.Message}";
            HasResults = false;
            hadError = true;
        } finally {
            if (cts == _filterCts) {
                IsBusy = false;
                if (hadError) _statusBar.ShowMessage(StatusText, StatusSeverity.Error);
                else PublishStatus();
            }
        }
    }

    /// <summary>
    /// Deselects every filter without querying. Intended to be followed by a new selection
    /// (which triggers the single re-query) when navigation starts a fresh filter set.
    /// </summary>
    public void ResetFilters() {
        if (SelectedLanguage is not null) SelectedLanguage.IsSelected = false;
        if (SelectedReading is not null) SelectedReading.IsSelected = false;
        if (SelectedRating is not null) SelectedRating.IsSelected = false;
        if (SelectedGenre is not null) SelectedGenre.IsSelected = false;

        SelectedLanguage = null;
        SelectedReading = null;
        SelectedRating = null;
        SelectedGenre = null;
    }

    /// <summary>
    /// Makes the genre with the given code the active genre filter (never toggles it off) and re-queries.
    /// Other filter categories are left untouched.
    /// </summary>
    public async Task SelectGenreAsync(string genreCode) {
        var node = _allGenreNodes.FirstOrDefault(n =>
            string.Equals(n.Code, genreCode, StringComparison.OrdinalIgnoreCase));

        if (node is null) {
            _statusBar.ShowMessage($"Genre \"{genreCode}\" was not found in the genre filter.");
            return;
        }

        if (node == SelectedGenre) return; // Already the active filter: no re-query needed.

        if (SelectedGenre is not null) SelectedGenre.IsSelected = false;
        SelectedGenre = node;
        node.IsSelected = true;
        ExpandPathTo(GenreTreeRoot, node);

        await ApplyFiltersAsync();
    }

    // Expands every ancestor of the target so the selected genre is visible in the tree.
    private static bool ExpandPathTo(IEnumerable<GenreNodeVm> nodes, GenreNodeVm target) {
        foreach (var node in nodes) {
            if (node == target) return true;
            if (!ExpandPathTo(node.Children, target)) continue;

            node.IsExpanded = true;
            return true;
        }

        return false;
    }

    // ── BooksDeleted callback ─────────────────────────────────────────────

    /// <summary>
    /// Updates filter counters when books are deleted.
    /// Author filter nodes are not shown on this tab, so only book counts are adjusted.
    /// </summary>
    private void OnBooksDeleted(BooksDeletedEventArgs args) {
        var delta = -args.BookIds.Count;

        SelectedLanguage?.UpdateBookCount(delta);
        SelectedReading?.UpdateBookCount(delta);
        SelectedRating?.UpdateBookCount(delta);
        SelectedGenre?.UpdateBookCount(delta);

        TotalCount = Math.Max(0, TotalCount + delta);
        StatusText = $"{TotalCount} books found.";
    }

    // ── Live counter adjustment callbacks ─────────────────────────────────

    /// <summary>Adjusts Reading counter nodes when a book's read status is toggled.</summary>
    private void OnBookReadingStatusChanged(BookDetailsVm book, bool oldReadValue) {
        var readDelta = book.Read ? 1 : -1;
        var unreadDelta = book.Read ? -1 : 1;

        foreach (var node in ReadingStatuses) {
            if (node.Code == "Read") node.UpdateBookCount(readDelta);
            if (node.Code == "Unread") node.UpdateBookCount(unreadDelta);
        }

        ApplyLiveFilterMembership(book);
    }

    /// <summary>Adjusts Rating counter nodes when a book's rating changes.</summary>
    private void OnBookRatingChanged(BookDetailsVm book, BookRating? oldRating, BookRating? newRating) {
        var oldCode = RatingPresentations.Book.For(oldRating).Code;
        var newCode = RatingPresentations.Book.For(newRating).Code;

        if (oldCode == newCode) return;

        foreach (var node in Ratings) {
            if (node.Code == oldCode) node.UpdateBookCount(-1);
            if (node.Code == newCode) node.UpdateBookCount(1);
        }

        ApplyLiveFilterMembership(book);
    }

    /// <summary>
    /// Adds/removes a book from the visible list based on whether it still matches the
    /// active filters, then keeps <see cref="TotalCount"/>/<see cref="StatusText"/> and the
    /// status bar in sync with the resulting list — avoids a full re-query for a single-book change.
    /// </summary>
    private void ApplyLiveFilterMembership(BookDetailsVm book) {
        if (MatchesActiveFilters(book)) Books.AddOrUpdateBook(book);
        else Books.RemoveBook(book.BookId);

        TotalCount = Books.Count;
        HasResults = Books.Count > 0;
        StatusText = HasResults ? $"{TotalCount} books found." : "No books match the selected filters.";
        PublishStatus();
    }

    // ── Filter tree builders ──────────────────────────────────────────────

    private void RebuildLanguages(IReadOnlyList<LanguageDto> dtos) {
        System.Windows.Application.Current.Dispatcher.Invoke(() => {
            var selected = SelectedLanguage?.Code;
            Languages.Clear();
            SelectedLanguage = null;

            foreach (var dto in dtos) {
                var node = new LanguageNodeVm(dto.Code, dto.DisplayName, dto.BookCount);
                if (dto.Code == selected) {
                    node.IsSelected = true;
                    SelectedLanguage = node;
                }

                Languages.Add(node);
            }
        });
    }

    private void RebuildReadingStatuses(ReadingCountersDto counters) {
        System.Windows.Application.Current.Dispatcher.Invoke(() => {
            var selected = SelectedReading?.Code;
            ReadingStatuses.Clear();
            SelectedReading = null;

            foreach (var node in new[] {
                         new ReadingNodeVm("Read", "Read", counters.ReadCount),
                         new ReadingNodeVm("Unread", "Unread", counters.UnreadCount)
                     }) {
                if (node.Code == selected) {
                    node.IsSelected = true;
                    SelectedReading = node;
                }

                ReadingStatuses.Add(node);
            }
        });
    }

    private void RebuildRatings(RatingCountersDto counters) {
        System.Windows.Application.Current.Dispatcher.Invoke(() => {
            var selected = SelectedRating?.Code;
            Ratings.Clear();
            SelectedRating = null;

            foreach (var entry in RatingPresentations.Book.Spectrum) {
                var node = new RatingNodeVm(entry, CountFor(counters, entry.Rating));
                if (node.Code == selected) {
                    node.IsSelected = true;
                    SelectedRating = node;
                }

                Ratings.Add(node);
            }
        });
    }

    private void RebuildGenreTree(IReadOnlyList<GenreDto> dtos) {
        System.Windows.Application.Current.Dispatcher.Invoke(() => {
            var selected = SelectedGenre?.Code;
            GenreTreeRoot.Clear();
            _allGenreNodes.Clear();
            SelectedGenre = null;

            var byId = dtos.ToDictionary(
                d => d.GenreId,
                d => new GenreNodeVm(d.Code, d.DisplayName, d.ParentId,
                    d.Status != GenreStatus.Unverified && d.ParentId is null, d.BookCount));

            foreach (var node in byId.Values) _allGenreNodes.Add(node);

            GenreNodeVm? unrecognizedRoot = null;

            foreach (var dto in dtos) {
                var node = byId[dto.GenreId];
                if (dto.Code == selected) {
                    node.IsSelected = true;
                    SelectedGenre = node;
                }

                if (dto.Status == GenreStatus.Unverified) {
                    (unrecognizedRoot ??= CreateUnrecognizedRoot()).Children.Add(node);
                    continue;
                }

                if (dto.ParentId.HasValue) {
                    if (byId.TryGetValue(dto.ParentId.Value, out var parent))
                        parent.Children.Add(node);
                    else
                        (unrecognizedRoot ??= CreateUnrecognizedRoot()).Children.Add(node);
                } else {
                    GenreTreeRoot.Add(node);
                }
            }

            if (unrecognizedRoot is not null) GenreTreeRoot.Add(unrecognizedRoot);
            ApplyGenreVisibilityFilter();
        });
    }

    /// <summary>Picks the counter for a rating level (null = unrated) from the DTO.</summary>
    private static int CountFor(RatingCountersDto counters, BookRating? rating) => rating switch {
        BookRating.Excellent => counters.ExcellentCount,
        BookRating.Interesting => counters.InterestingCount,
        BookRating.Readable => counters.ReadableCount,
        BookRating.Bland => counters.BlandCount,
        BookRating.Poor => counters.PoorCount,
        _ => counters.UnratedCount
    };

    private GenreNodeVm CreateUnrecognizedRoot() {
        var root = new GenreNodeVm(UnrecognizedCode, UnrecognizedDisplayName, parentId: null, isRoot: true);
        _allGenreNodes.Add(root);
        return root;
    }

    private void ApplyGenreVisibilityFilter() {
        foreach (var root in GenreTreeRoot)
            root.ApplyVisibilityFilter(HideEmptyGenres);
    }

    private bool MatchesActiveFilters(BookDetailsVm book) {
        if (SelectedLanguage is not null &&
            book.Language != SelectedLanguage.DisplayName &&
            book.Language != SelectedLanguage.Code)
            return false;

        if (SelectedReading is not null) {
            switch (SelectedReading.Code) {
                case "Read" when !book.Read:
                case "Unread" when book.Read:
                    return false;
            }
        }

        if (SelectedRating is not null && RatingPresentations.Book.For(book.Rate).Code != SelectedRating.Code)
            return false;

        if (SelectedGenre is not null) {
            // Mirrors IncludeSubgenres: a book matches when it has the selected genre or any of its descendants.
            var accepted = CollectCodes(SelectedGenre);
            if (!book.GenreLinks.Any(g => accepted.Contains(g.Code)))
                return false;
        }

        return true;
    }

    private static HashSet<string> CollectCodes(GenreNodeVm node) {
        var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { node.Code };
        foreach (var child in node.Children)
            codes.UnionWith(CollectCodes(child));
        return codes;
    }

    // ── MediatR helper ───────────────────────────────────────────────────

    /// <summary>Sends a request on a background thread; the caller resumes on its own context.</summary>
    private Task<T> SendAsync<T>(IRequest<T> request, CancellationToken ct = default) =>
        Task.Run(async () => {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            return await mediator.Send(request, ct);
        }, ct);
}
