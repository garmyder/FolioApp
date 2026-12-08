// Folio.UI/Converters/BoolToReadTextConverter.cs

using System.Globalization;
using System.Windows.Data;

namespace Folio.UI.Converters;

public sealed class BoolToReadTextConverter : IValueConverter {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? "Yes" : "No";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
