// Folio.UI/Converters/IsNotNullConverter.cs

using System.Globalization;
using System.Windows.Data;

namespace Folio.UI.Converters;

public sealed class IsNotNullConverter : IValueConverter {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is not null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
