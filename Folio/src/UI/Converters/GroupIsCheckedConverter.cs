// src/UI/Converters/GroupIsCheckedConverter.cs

using System.Collections;
using System.Globalization;
using System.Windows.Data;
using Folio.UI.ViewModels;

namespace Folio.UI.Converters;

/// <summary>
/// Computes tri-state checkbox value from a group's book selection.
/// Supports nested groups (e.g., Author -> Series -> Books).
/// Binding[0] = CollectionViewGroup.Items
/// Binding[1] = SelectionVersion (acts as update trigger only)
/// </summary>
public sealed class GroupIsCheckedConverter : IMultiValueConverter {
    public object? Convert(object[] values, Type targetType, object? parameter, CultureInfo culture) {
        if (values[0] is not IEnumerable items) return false;

        // Collect all books recursively, regardless of the nesting level of groups
        var books = FlattenItems(items).ToList();
        if (books.Count == 0) return false;

        var selected = books.Count(b => b.IsSelected);
        return selected == 0 ? false
            : selected == books.Count ? true
            : (bool?)null; // indeterminate (невизначений стан)
    }

    // Recursive helper for collecting books from groups
    private static IEnumerable<BookDetailsVm> FlattenItems(IEnumerable items) {
        foreach (var item in items) {
            switch (item) {
                case CollectionViewGroup group: {
                    foreach (var leaf in FlattenItems(group.Items))
                        yield return leaf;
                    break;
                }
                case BookDetailsVm book:
                    yield return book;
                    break;
            }
        }
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
