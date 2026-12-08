// Folio.Plugins.Reader/Rendering/PageHeightConverter.cs

using System.Globalization;
using System.Windows.Data;

namespace Folio.Plugins.Reader.Rendering;

/// <summary>Converts the viewer height into the maximum image height by subtracting the reserved page padding.</summary>
internal sealed class PageHeightConverter : IValueConverter {
    private const double MinimumHeight = 80;

    public static PageHeightConverter Instance { get; } = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
        var viewportHeight = value is double height ? height : 0d;
        var reserved = parameter is double padding ? padding : 0d;
        return Math.Max(MinimumHeight, viewportHeight - reserved);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}