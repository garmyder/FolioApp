// src/UI/Behaviors/ListViewColumnStretchBehavior.cs

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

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

        if ((bool)e.NewValue)
            lv.SizeChanged += OnSizeChanged;
        else
            lv.SizeChanged -= OnSizeChanged;
    }

    private static void OnSizeChanged(object sender, SizeChangedEventArgs e) {
        if (sender is not ListView lv) return;
        if (lv.View is not GridView gv || gv.Columns.Count < 2) return;

        var scrollViewer = GetScrollViewer(lv);
        var scrollBarWidth = scrollViewer?.ActualWidth > 0
            ? lv.ActualWidth - scrollViewer.ActualWidth
            : SystemParameters.VerticalScrollBarWidth;

        var availableWidth = lv.ActualWidth
                             - (lv.BorderThickness.Left + lv.BorderThickness.Right)
                             - (lv.Padding.Left + lv.Padding.Right)
                             - scrollBarWidth;

        var stretchColumn = gv.Columns.FirstOrDefault(GetStretch) ?? gv.Columns[0];
        var fixedWidth = gv.Columns.Where(c => c != stretchColumn).Sum(c => c.ActualWidth);
        var stretch = Math.Max(0, availableWidth - fixedWidth - ColumnPadding);
        stretchColumn.Width = stretch;
    }

    private static ScrollViewer? GetScrollViewer(DependencyObject obj) {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++) {
            var child = VisualTreeHelper.GetChild(obj, i);
            if (child is ScrollViewer sv) return sv;
            var result = GetScrollViewer(child);
            if (result is not null) return result;
        }
        return null;
    }
}
