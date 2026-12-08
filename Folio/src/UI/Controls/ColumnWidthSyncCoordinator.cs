// src/UI/Controls/ColumnWidthSyncCoordinator.cs

using Folio.Core.Settings;

namespace Folio.UI.Controls;

/// <summary>
/// Synchronizes column widths between multiple registered <see cref="IColumnWidthSyncTarget"/> instances.
/// Keeps the widths the user defined in this session; they override saved ones per column.
/// </summary>
public sealed class ColumnWidthSyncCoordinator {
    // Widths are rounded to whole pixels, so half a pixel separates "same" from "changed".
    private const double WidthTolerance = 0.5;

    private readonly List<IColumnWidthSyncTarget> _targets = [];
    private BookColumnWidths? _current;

    /// <summary>
    /// Registers a target for synchronization (idempotent).
    /// On its first data load the target receives the saved widths overridden by session ones.
    /// </summary>
    public void Register(IColumnWidthSyncTarget target, Func<BookColumnWidths>? savedWidthsProvider = null) {
        ArgumentNullException.ThrowIfNull(target);
        if (_targets.Contains(target)) return;

        _targets.Add(target);
        target.ColumnWidthsChanged += OnColumnWidthsChanged;

        if (savedWidthsProvider is not null)
            target.FirstDataLoaded += () => target.ApplyColumnWidths(Resolve(savedWidthsProvider()), deferred: true);
    }

    /// <summary>Unregisters a target (e.g. on control unload).</summary>
    public void Unregister(IColumnWidthSyncTarget target) {
        if (_targets.Remove(target))
            target.ColumnWidthsChanged -= OnColumnWidthsChanged;
    }

    /// <summary>
    /// Returns <paramref name="saved"/> with the widths defined by the user in this session applied on top.
    /// Use it as the value to persist: columns the user never touched keep their saved width.
    /// </summary>
    public BookColumnWidths Resolve(BookColumnWidths saved) =>
        _current is null ? saved : Merge(saved, _current);

    private void OnColumnWidthsChanged(object? sender, BookColumnWidths widths) {
        var merged = Merge(_current, widths);

        // Drops layout echoes and ends any ping-pong between targets.
        if (IsSame(_current, merged)) return;

        _current = merged;

        foreach (var target in _targets)
            if (!ReferenceEquals(target, sender))
                target.ApplyColumnWidths(merged);
    }

    // A value <= 0 means "not defined" and keeps the previous one.
    private static BookColumnWidths Merge(BookColumnWidths? current, BookColumnWidths update) => new() {
        Title = update.Title > 0 ? update.Title : current?.Title ?? 0,
        Genres = update.Genres > 0 ? update.Genres : current?.Genres ?? 0,
        Collections = 0
    };

    private static bool IsSame(BookColumnWidths? current, BookColumnWidths next) =>
        current is not null
        && Math.Abs(current.Title - next.Title) < WidthTolerance
        && Math.Abs(current.Genres - next.Genres) < WidthTolerance;
}
