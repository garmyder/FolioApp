// Folio.UI/Converters/InverseBoolToVisibilityConverter.cs

using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Folio.UI.Converters;

public sealed class InverseBoolToVisibilityConverter : IValueConverter {
    public object Convert( object? value, Type targetType, object? parameter, CultureInfo culture) {
        return value is bool b && !b ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack( object? value, Type targetType, object? parameter, CultureInfo culture) {
        return value is Visibility v ? v != Visibility.Visible : DependencyProperty.UnsetValue;
    }
}
