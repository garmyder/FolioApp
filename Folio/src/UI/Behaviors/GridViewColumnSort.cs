// src/UI/Behaviors/GridViewColumnSort.cs

using System.Windows;

namespace Folio.UI.Behaviors;

/// <summary>Attached property that names the sort key of a GridView column.</summary>
public static class GridViewColumnSort {
    public static readonly DependencyProperty KeyProperty =
        DependencyProperty.RegisterAttached("Key", typeof(string), typeof(GridViewColumnSort));

    public static string? GetKey(DependencyObject column) => (string?)column.GetValue(KeyProperty);
    public static void SetKey(DependencyObject column, string? value) => column.SetValue(KeyProperty, value);
}
