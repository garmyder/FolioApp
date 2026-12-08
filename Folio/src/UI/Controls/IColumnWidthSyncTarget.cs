// src/UI/Controls/IColumnWidthSyncTarget.cs

using Folio.Core.Settings;

namespace Folio.UI.Controls;

/// <summary>
/// Represents a participant in column-width synchronization.
/// Implementations notify when the user changes column widths and
/// can receive widths originating from another participant.
/// </summary>
public interface IColumnWidthSyncTarget {
    /// <summary>
    /// Raised once when the first real dataset is bound to the grid.
    /// Used by <see cref="ColumnWidthSyncCoordinator"/> to defer applying saved widths
    /// until the DataGrid has measured its columns.
    /// </summary>
    event Action? FirstDataLoaded;

    /// <summary>
    /// Raised when the user changes one or more column widths.
    /// </summary>
    event EventHandler<BookColumnWidths>? ColumnWidthsChanged;

    /// <summary>
    /// Applies widths — either from persistence (deferred, with opacity flash suppression)
    /// or from another sync participant (immediate).
    /// Implementations must not re-raise <see cref="ColumnWidthsChanged"/> while applying.
    /// </summary>
    void ApplyColumnWidths(BookColumnWidths widths, bool deferred = false);
}
