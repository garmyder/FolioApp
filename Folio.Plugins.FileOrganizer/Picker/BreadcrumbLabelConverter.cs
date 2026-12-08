// Folio.Plugins.FileOrganizer/Picker/BreadcrumbLabelConverter.cs

using System.Globalization;
using System.Windows.Data;

namespace Folio.Plugins.FileOrganizer.Picker;

/// <summary>
/// Displays the library root's breadcrumb segment (whose Name is empty) with a friendly label.
/// </summary>
public sealed class BreadcrumbLabelConverter : IValueConverter {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string { Length: 0 } or null ? "Library" : value;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
