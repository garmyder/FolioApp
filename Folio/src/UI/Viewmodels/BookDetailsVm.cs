// src/UI/ViewModels/BookDetailsVm.cs

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts;
using Folio.Contracts.DTOs;
using Folio.Core.Domain;

namespace Folio.UI.ViewModels;

/// <summary>
/// Flat view model representing a single book row in the DataGrid.
/// Notifies the parent <see cref="BooksListVm"/> when selection changes.
/// </summary>
public sealed partial class BookDetailsVm : ObservableObject {
    private readonly Action? _onSelectionChanged;

    // ── Identity ─────────────────────────────────────────────────────────

    public long BookId { get; }
    public string? Format { get; }
    /// <summary>Format as the plugin API sees it; used to pick the plugin that opens the book.</summary>
    public BookFormat FormatKind { get; }
    public IReadOnlyList<long> AuthorIds { get; private set; }

    /// <summary>
    /// Collections this book currently belongs to. Mutated in place
    /// (add/remove) rather than replaced, so existing bindings stay intact.
    /// </summary>
    public ObservableCollection<CollectionTagVm> Collections { get; } = [];

    // ── Mutable state ────────────────────────────────────────────────────
    // Title/AuthorName/SeriesName/SeriesNumber/Language/Genres/Annotation are
    // observable because plugins (metadata editor) can change them after load,
    // and BooksListVm relies on LiveSortingProperties/LiveGroupingProperties
    // over exactly these names to keep sort order and group headers current.

    [ObservableProperty] private string _title;
    [ObservableProperty] private string _authorName;
    [ObservableProperty] private string? _seriesName;
    [ObservableProperty] private string? _seriesNumber;
    [ObservableProperty] private string? _language;
    [ObservableProperty] private string? _genres;
    [ObservableProperty] private string? _annotation;
    [ObservableProperty] private bool _read;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(RatingEntry))] private BookRating? _rate;
    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private byte[]? _cover;
    /// <summary>Physical file of the book; recreated on refresh so the size stays current.</summary>
    [ObservableProperty] private BookFileVm? _bookFile;
    /// <summary>Genres of the book as (code, name) pairs; rendered as links in the details panel.</summary>
    [ObservableProperty] private IReadOnlyList<GenreRefDto> _genreLinks;

    /// <summary>Icon, label and sort key for the current rating; recalculated whenever <see cref="Rate"/> changes.</summary>
    public RatingEntry<BookRating> RatingEntry => RatingPresentations.Book.For(Rate);

    /// <summary>Genre names parsed from <see cref="Genres"/>; rendered as links in the details panel.</summary>
    public IReadOnlyList<string> GenreNames =>
        Genres?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];

    // ── Constructor ──────────────────────────────────────────────────────

    public BookDetailsVm(BookDto dto, Action? onSelectionChanged = null) {
        _onSelectionChanged = onSelectionChanged;

        BookId = dto.BookId;
        Format = dto.Format.ToCode();
        FormatKind = dto.Format;
        Cover = dto.Cover;
        AuthorIds = dto.AuthorIds;

        _title = dto.Title;
        _authorName = dto.AuthorName;
        _seriesName = dto.SeriesName ?? "[No series]";
        _seriesNumber = dto.SeriesNumber;
        _language = dto.Language;
        _genres = dto.Genres;
        _genreLinks = dto.GenreItems ?? [];
        _annotation = dto.Annotation;
        _read = dto.Read;
        _rate = dto.Rate;
        _bookFile = CreateBookFile(dto.FilePath);

        foreach (var c in dto.Collections)
            Collections.Add(new CollectionTagVm(c.CollectionId, c.Name));
    }

    // ── Partial hooks ─────────────────────────────────────────────────────

    partial void OnIsSelectedChanged(bool value) => _onSelectionChanged?.Invoke();

    // ── Internal API ──────────────────────────────────────────────────────

    internal void SetIsSelectedSilent(bool value) {
        IsSelected = value;
        OnPropertyChanged(nameof(IsSelected));
    }

    /// <summary>
    /// Updates ALL mutable state from a refreshed DTO — display fields
    /// (editable via plugins) as well as interaction state (read/rate/collections).
    /// </summary>
    internal void UpdateFrom(BookDto dto) {
        Title = dto.Title;
        AuthorName = dto.AuthorName;
        SeriesName = dto.SeriesName ?? "[No series]";
        SeriesNumber = dto.SeriesNumber;
        Language = dto.Language;
        Genres = dto.Genres;
        GenreLinks = dto.GenreItems ?? [];
        Annotation = dto.Annotation;
        AuthorIds = dto.AuthorIds;
        Cover = dto.Cover;
        BookFile = CreateBookFile(dto.FilePath);

        Read = dto.Read;
        Rate = dto.Rate;
        SyncCollections(dto.Collections);
    }

    internal void AddCollection(CollectionTagVm tag) {
        if (Collections.Any(c => c.CollectionId == tag.CollectionId)) return;
        Collections.Add(tag);
    }

    internal void RemoveCollection(long collectionId) {
        var tag = Collections.FirstOrDefault(c => c.CollectionId == collectionId);
        if (tag is not null)
            Collections.Remove(tag);
    }

    private static BookFileVm? CreateBookFile(string? path) =>
        string.IsNullOrWhiteSpace(path) ? null : new BookFileVm(path);

    private void SyncCollections(IReadOnlyList<CollectionMenuItemDto> source) {
        var incomingIds = source.Select(c => c.CollectionId).ToHashSet();

        foreach (var stale in Collections.Where(c => !incomingIds.Contains(c.CollectionId)).ToList())
            Collections.Remove(stale);

        var existingIds = Collections.Select(c => c.CollectionId).ToHashSet();
        foreach (var c in source.Where(c => !existingIds.Contains(c.CollectionId)))
            Collections.Add(new CollectionTagVm(c.CollectionId, c.Name));
    }
}
