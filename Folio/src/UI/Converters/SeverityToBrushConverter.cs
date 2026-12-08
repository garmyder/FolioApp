// src/UI/Converters/SeverityToBrushConverter.cs

using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Folio.UI.Services;

namespace Folio.UI.Converters;

/// <summary>Maps <see cref="StatusSeverity"/> to a <see cref="SolidColorBrush"/> for status-bar text color.</summary>
[ValueConversion(typeof(StatusSeverity), typeof(SolidColorBrush))]
public sealed class SeverityToBrushConverter : IValueConverter {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is StatusSeverity severity
            ? severity switch {
                StatusSeverity.Success => Brushes.DarkGreen,
                StatusSeverity.Warning => Brushes.DarkOrange,
                StatusSeverity.Error => Brushes.Crimson,
                _ => Brushes.Black
            }
            : Brushes.Black;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
