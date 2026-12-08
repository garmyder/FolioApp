// Folio.Plugins.Reader/ReaderVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Formats.Abstractions.Content;

namespace Folio.Plugins.Reader;

/// <summary>Flattened table-of-contents row; <see cref="Depth"/> drives the indentation.</summary>
public sealed record TocItem(string Title, int ChapterIndex, int Depth) {
    public System.Windows.Thickness Indent => new(Depth * 16, 0, 0, 0);
}

/// <summary>State of the reader window: current chapter, reading progress, page numbers and navigation availability.</summary>
public sealed partial class ReaderVm : ObservableObject {
    // Characters before each chapter: weights progress by amount of text instead of chapter count.
    private readonly int[] _charsBefore;

    // Pages of every chapter under the current layout; 0 means "not paginated yet".
    private readonly int[] _measuredPages;

    public ReaderVm(BookContent book, AppearanceVm appearance) {
        Book = book;
        Appearance = appearance;
        BookKey = BookIdentity.KeyFor(book);
        TocItems = Flatten(book.Toc, 0).ToList();

        _charsBefore = new int[book.Chapters.Count];
        _measuredPages = new int[book.Chapters.Count];

        var sum = 0;
        for (var i = 0; i < _charsBefore.Length; i++) {
            _charsBefore[i] = sum;
            sum += book.Chapters[i].TextLength;
        }
    }

    public BookContent Book { get; }
    public AppearanceVm Appearance { get; }
    /// <summary>Stable key of the book for persisted reading positions.</summary>
    public string BookKey { get; }
    public string Title => Book.Title;
    public IReadOnlyList<TocItem> TocItems { get; }
    public int LastChapterIndex => Book.Chapters.Count - 1;

    [ObservableProperty] private int _chapterIndex;

    /// <summary>Share of the book read up to the end of the current page, 0..1.</summary>
    [ObservableProperty] private double _progress;

    /// <summary>Number of the current page in the whole book; prefixed with "~" when earlier chapters are only estimated.</summary>
    [ObservableProperty] private string _pageLabel = string.Empty;

    [ObservableProperty] private bool _canGoNext;
    [ObservableProperty] private bool _canGoPrevious;

    /// <summary>Recomputes progress, page label and navigation availability from the paging state of the current chapter.</summary>
    /// <param name="pageCountFinal">True when pagination of the chapter is complete, so its page count can be trusted.</param>
    public void UpdatePaging(int pageNumber, int pageCount, bool canPageNext, bool canPagePrevious, bool pageCountFinal) {
        var chapter = Book.Chapters[ChapterIndex];
        var pageShare = pageCount > 0 ? Math.Clamp(pageNumber / (double)pageCount, 0d, 1d) : 0d;

        Progress = (_charsBefore[ChapterIndex] + chapter.TextLength * pageShare) / Book.TotalTextLength;
        CanGoNext = canPageNext || ChapterIndex < LastChapterIndex;
        CanGoPrevious = canPagePrevious || ChapterIndex > 0;

        if (!pageCountFinal || pageCount <= 0) return;

        _measuredPages[ChapterIndex] = pageCount;
        PageLabel = BuildPageLabel(pageNumber);
    }

    /// <summary>Forgets all measured page counts; called when the layout (typography, window size) changes.</summary>
    public void InvalidateMeasurements() {
        Array.Clear(_measuredPages);
        PageLabel = string.Empty;
    }

    /// <summary>Returns the table-of-contents row that contains the given chapter.</summary>
    public TocItem? FindCurrentTocItem() => TocItems.LastOrDefault(item => item.ChapterIndex <= ChapterIndex);

    // Earlier chapters count with their real page numbers when they were paginated, otherwise they are estimated
    // from the average page capacity and the number is marked as approximate.
    private string BuildPageLabel(int pageNumber) {
        var charsPerPage = AverageCharsPerPage();
        double before = 0;
        var exact = true;

        for (var i = 0; i < ChapterIndex; i++) {
            if (_measuredPages[i] > 0) {
                before += _measuredPages[i];
            } else {
                before += Math.Max(1d, Book.Chapters[i].TextLength / charsPerPage);
                exact = false;
            }
        }

        return $"{(exact ? string.Empty : "~")}{Math.Round(before + pageNumber)}";
    }

    // Never zero here: the current chapter has just been measured.
    private double AverageCharsPerPage() {
        double chars = 0, pages = 0;

        for (var i = 0; i < _measuredPages.Length; i++) {
            if (_measuredPages[i] == 0) continue;

            chars += Book.Chapters[i].TextLength;
            pages += _measuredPages[i];
        }

        return chars / pages;
    }

    private static IEnumerable<TocItem> Flatten(IEnumerable<TocEntry> entries, int depth) {
        foreach (var entry in entries) {
            yield return new TocItem(entry.Title, entry.ChapterIndex, depth);

            foreach (var child in Flatten(entry.Children, depth + 1))
                yield return child;
        }
    }
}
