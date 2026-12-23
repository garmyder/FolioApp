// src/UI/Converters/EnumEqualsConverter.cs

using System.Globalization;
using System.Windows.Data;

namespace Folio.UI.Converters;

public sealed class EnumEqualsConverter : IValueConverter {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) {
        if (value is null || parameter is null)
            return false;

        return value.Equals(parameter);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) {
        // IMPORTANT: OneWay only → no ConvertBack logic needed
        throw new NotSupportedException("EnumEqualsConverter supports OneWay binding only.");
    }
}
