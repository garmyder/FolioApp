// src/Core/Settings/WindowLayoutSettings.cs

namespace Folio.Core.Settings;

/// <summary>
/// Persisted widths of the resizable columns in BooksDataGridControl.
/// Zero means "not yet saved — use the default star/pixel layout".
/// Shared across all three grid instances (Authors, Books, Collections tabs).
/// </summary>
public sealed class BookColumnWidths {
    /// <summary>Pixel width of the Title column. Default matches the XAML MinWidth.</summary>
    public double Title { get; set; } = 0;

    /// <summary>Pixel width of the Genres column. Default matches the XAML MinWidth.</summary>
    public double Genres { get; set; } = 0;

    /// <summary>Pixel width of the Collections column (star, fills remaining space).</summary>
    public double Collections { get; set; } = 0;
}

/// <summary>
/// Persisted main window geometry, per-tab splitter positions, and book-grid column widths.
/// Read once at startup, written once on shutdown.
/// </summary>
public sealed class WindowLayoutSettings {
    public double Left { get; set; } = 100;
    public double Top { get; set; } = 100;
    public double Width { get; set; } = 1000;
    public double Height { get; set; } = 600;
    public bool IsMaximized { get; set; }

    /// <summary>Left column width on the Authors tab (author list).</summary>
    public double AuthorsSplitterWidth { get; set; } = 280;

    /// <summary>Left column width on the Books tab (filters panel).</summary>
    public double BooksSplitterWidth { get; set; } = 220;

    /// <summary>Left column width on the Collections tab (collections list).</summary>
    public double CollectionsSplitterWidth { get; set; } = 220;

    /// <summary>Height of the book detail panel in BooksDataGridControl.</summary>
    public double DetailsPanelHeight { get; set; } = 180;

    /// <summary>Persisted widths of the resizable DataGrid columns shared across all book-grid instances.</summary>
    public BookColumnWidths BookColumns { get; set; } = new();
}
