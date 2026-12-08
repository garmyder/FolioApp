// src/UI/Converters/BoolToFontWeightConverter.cs

namespace Folio.UI.Converters;

using System.Globalization;
using System.Windows;
using System.Windows.Data;

/// <summary>
/// Converts a boolean to a FontWeight.
/// True → Bold (selected filter item), False → Normal.
/// </summary>
public sealed class BoolToFontWeightConverter : IValueConverter {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) {
        bool isSelected = value is true;

        // Checking if the XAML has asked to change the font size
        if (parameter is string paramStr && paramStr.Equals("size", StringComparison.OrdinalIgnoreCase)) {
            return isSelected ? 14.0 : 11.0; // FontSize (double)
        }

        // By default, we return bold
        return isSelected ? FontWeights.Bold : FontWeights.Normal;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
