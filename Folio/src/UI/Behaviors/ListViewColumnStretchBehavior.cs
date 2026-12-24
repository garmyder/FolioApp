// src/UI/Behaviors/ListViewColumnStretchBehavior.cs

using System.Windows;
using System.Windows.Controls;

namespace Folio.UI.Behaviors;

/// <summary>
/// Stretches the first GridView column to fill available ListView width,
/// leaving the remaining columns at their fixed widths.
/// </summary>
public static class ListViewColumnStretchBehavior {
    private const double ColumnPadding = 4.0;

    /// <summary>
    /// Marks the GridView column that takes the free width. When no column is marked,
    /// the first column is stretched (the original behavior).
    /// </summary>
    public static readonly DependencyProperty StretchProperty =
        DependencyProperty.RegisterAttached(
            "Stretch",
            typeof(bool),
            typeof(ListViewColumnStretchBehavior),
            new PropertyMetadata(false));

    public static bool GetStretch(GridViewColumn column) => (bool)column.GetValue(StretchProperty);
    public static void SetStretch(GridViewColumn column, bool value) => column.SetValue(StretchProperty, value);

    public static readonly DependencyProperty EnabledProperty =
        DependencyProperty.RegisterAttached(
            "Enabled",
            typeof(bool),
            typeof(ListViewColumnStretchBehavior),
            new PropertyMetadata(false, OnEnabledChanged));

    public static bool GetEnabled(ListView lv) => (bool)lv.GetValue(EnabledProperty);
    public static void SetEnabled(ListView lv, bool value) => lv.SetValue(EnabledProperty, value);

    private static void OnEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) {
        if (d is not ListView lv) return;

        var handler = new ScrollChangedEventHandler(OnScrollChanged);
        if ((bool)e.NewValue)
            lv.AddHandler(ScrollViewer.ScrollChangedEvent, handler);
        else
            lv.RemoveHandler(ScrollViewer.ScrollChangedEvent, handler);
    }

    /// <summary>
    /// Re-stretches the column whenever the viewport width changes: on the first layout, on resize,
    /// and when the vertical scrollbar appears or disappears.
    /// </summary>
    private static void OnScrollChanged(object sender, ScrollChangedEventArgs e) {
        // The GridView header has its own nested ScrollViewer; only the ListView's one is relevant.
        if (sender is ListView lv
            && e.OriginalSource is ScrollViewer viewer
            && viewer.TemplatedParent == lv
            && e.ViewportWidthChange != 0)
            StretchColumn(lv, viewer.ViewportWidth);
    }

    /// <summary>Gives the stretch column all the viewport width not taken by the fixed columns.</summary>
    private static void StretchColumn(ListView lv, double viewportWidth) {
        if (lv.View is not GridView { Columns: { Count: > 1 } columns }) return;

        var stretchColumn = columns.FirstOrDefault(GetStretch) ?? columns[0];
        var fixedWidth = columns.Where(c => c != stretchColumn).Sum(c => c.ActualWidth);
        stretchColumn.Width = Math.Max(0, viewportWidth - fixedWidth - ColumnPadding);
    }
}
