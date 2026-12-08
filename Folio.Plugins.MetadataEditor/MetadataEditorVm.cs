// Folio.Plugins.MetadataEditor/MetadataEditorVm.cs

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Contracts.DTOs;
using Folio.PluginApi;
using Microsoft.Win32;

namespace Folio.Plugins.MetadataEditor;

/// <summary>
/// Edits FB2 title-info metadata for one or more books at once.
/// A field is editable only when every selected book currently shares the same value;
/// for a single book every field is trivially shared, so this single VM covers both
/// the single-book and multi-book cases.
/// Authors are never edited here (read-only display only): author identity is managed
/// exclusively from the Authors tab.
/// </summary>
public sealed partial class MetadataEditorVm : ObservableObject {
    private readonly IPluginHostContext _host;
    private readonly IReadOnlyList<long> _bookIds;
    private Dictionary<long, BookTitleMetadataDto> _originals = new();

    private const string MultipleValuesPlaceholder = "(multiple values)";

    public int BookCount => _bookIds.Count;

    public string HeaderText => BookCount == 1
        ? "Editing 1 book. Only fields shared across the selection are editable."
        : $"Editing {BookCount} books. Only fields shared across the selection are editable.";

    [ObservableProperty] private string _titleText = string.Empty;
    [ObservableProperty] private bool _isTitleShared;

    [ObservableProperty] private string _authorsDisplay = string.Empty;

    [ObservableProperty] private string _genresText = string.Empty;
    [ObservableProperty] private bool _isGenresShared;

    [ObservableProperty] private string _languageText = string.Empty;
    [ObservableProperty] private bool _isLanguageShared;

    [ObservableProperty] private string _seriesNameText = string.Empty;
    [ObservableProperty] private bool _isSeriesNameShared;

    [ObservableProperty] private string _seriesNumberText = string.Empty;
    [ObservableProperty] private bool _isSeriesNumberShared;

    [ObservableProperty] private string _dateText = string.Empty;
    [ObservableProperty] private bool _isDateShared;

    [ObservableProperty] private string _annotationText = string.Empty;

    [ObservableProperty] private bool _isBusy;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    public bool Confirmed { get; private set; }
    public event Action? CloseRequested;
    public bool CanEditCover => BookCount == 1;

    public MetadataEditorVm(IPluginHostContext host, IReadOnlyList<long> bookIds) {
        _host = host;
        _bookIds = bookIds;
    }

    public async Task LoadAsync(CancellationToken ct = default) {
        IsBusy = true;
        try {
            _originals = new Dictionary<long, BookTitleMetadataDto>();
            foreach (var bookId in _bookIds)
                _originals[bookId] = await _host.Metadata.GetTitleMetadataAsync(bookId, ct);

            var all = _originals.Values.ToList();

            IsTitleShared = AllEqual(all.Select(m => m.Title));
            TitleText = IsTitleShared ? all[0].Title : MultipleValuesPlaceholder;

            AuthorsDisplay = await ResolveAuthorsDisplayAsync(ct);

            IsGenresShared = AllEqual(all.Select(m => m.Genres), MetadataTextFormat.GenresEqual);
            GenresText = IsGenresShared ? MetadataTextFormat.FormatGenres(all[0].Genres) : MultipleValuesPlaceholder;

            IsLanguageShared = AllEqual(all.Select(m => m.Language));
            LanguageText = IsLanguageShared ? all[0].Language ?? string.Empty : MultipleValuesPlaceholder;

            IsSeriesNameShared = AllEqual(all.Select(m => m.SeriesName));
            SeriesNameText = IsSeriesNameShared ? all[0].SeriesName ?? string.Empty : MultipleValuesPlaceholder;

            IsSeriesNumberShared = AllEqual(all.Select(m => m.SeriesNumber));
            SeriesNumberText = IsSeriesNumberShared ? all[0].SeriesNumber ?? string.Empty : "—";

            IsDateShared = AllEqual(all.Select(m => m.Date));
            DateText = IsDateShared ? all[0].Date ?? string.Empty : MultipleValuesPlaceholder;

            var annotationShared = AllEqual(all.Select(m => m.Annotation));
            AnnotationText = annotationShared ? all[0].Annotation ?? string.Empty : MultipleValuesPlaceholder;
        } catch (Exception ex) {
            ErrorMessage = ex.Message;
        } finally {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Resolves the authors display text by library identity (AuthorIds), not by raw
    /// FB2 file text — formatting in the file can differ across books even when every
    /// selected book belongs to the exact same library Author record(s).
    /// </summary>
    private async Task<string> ResolveAuthorsDisplayAsync(CancellationToken ct) {
        var books = await _host.Catalog.GetBooksByIdsAsync(_bookIds, ct);
        var byId = books.ToDictionary(b => b.BookId);

        var authorIdSets = _bookIds
            .Select(id => byId.TryGetValue(id, out var b) ? b.AuthorIds.OrderBy(x => x).ToList() : [])
            .ToList();

        var shared = authorIdSets.Skip(1).All(set => set.SequenceEqual(authorIdSets[0]));
        if (!shared) return MultipleValuesPlaceholder;

        return byId.TryGetValue(_bookIds[0], out var first) ? first.AuthorName : MultipleValuesPlaceholder;
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync(CancellationToken ct = default) {
        IsBusy = true;
        ErrorMessage = null;
        try {
            var updates = new Dictionary<long, BookTitleMetadataDto>();

            foreach (var (bookId, original) in _originals) {
                var dto = new BookTitleMetadataDto(
                    IsTitleShared ? TitleText.Trim() : original.Title,
                    original.Authors, // authors are never edited here
                    IsGenresShared ? MetadataTextFormat.ParseGenres(GenresText) : original.Genres,
                    IsLanguageShared ? NullIfEmpty(LanguageText) : original.Language,
                    IsSeriesNameShared ? NullIfEmpty(SeriesNameText) : original.SeriesName,
                    IsSeriesNumberShared ? NullIfEmpty(SeriesNumberText) : original.SeriesNumber,
                    IsDateShared ? NullIfEmpty(DateText) : original.Date,
                    original.Annotation); // annotation is never edited here

                updates[bookId] = dto;
            }

            var result = await _host.Metadata.UpdateTitleMetadataBatchAsync(updates, ct);

            if (!result.AllSucceeded) {
                ErrorMessage = $"{result.FailedBookIds.Count} of {updates.Count} book(s) failed to update.";
                return;
            }

            Confirmed = true;
            CloseRequested?.Invoke();
        } catch (Exception ex) {
            ErrorMessage = ex.Message;
        } finally {
            IsBusy = false;
        }
    }

    private bool CanSave() => !IsBusy && (!IsTitleShared || !string.IsNullOrWhiteSpace(TitleText));

    [RelayCommand]
    private void Cancel() {
        Confirmed = false;
        CloseRequested?.Invoke();
    }

    private static string? NullIfEmpty(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static bool AllEqual<T>(IEnumerable<T> values) => values.Distinct().Count() <= 1;

    private static bool AllEqual<T>(IEnumerable<T> values, Func<T, T, bool> equals) {
        var list = values.ToList();
        return list.Count <= 1 || list.Skip(1).All(v => equals(v, list[0]));
    }

    [RelayCommand(CanExecute = nameof(CanEditCover))]
    private void LoadCover() {
        var dialog = new OpenFileDialog { Filter = "Images (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
        if (dialog.ShowDialog() != true) return;

        var mimeType = MimeTypeFromExtension(dialog.FileName);
        if (mimeType is null) {
            ErrorMessage = "Unsupported image format.";
            return;
        }

        var imageBytes = File.ReadAllBytes(dialog.FileName);
        var previewVm = new CoverPreviewVm(_host, _bookIds[0], imageBytes, mimeType);
        new CoverPreviewWindow(previewVm).ShowDialog();
    }

    private static string? MimeTypeFromExtension(string path) => Path.GetExtension(path).ToLowerInvariant() switch {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        _ => null
    };
}
