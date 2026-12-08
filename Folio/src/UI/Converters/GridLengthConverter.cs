// src/UI/Converters/GridLengthConverter.cs

using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Folio.UI.Converters;

/// <summary>
/// Converts between <see cref="double"/> (VM splitter-width property) and
/// <see cref="GridLength"/> (XAML <c>ColumnDefinition.Width</c>).
/// Enables TwoWay binding so splitter drags persist back to the ViewModel.
/// </summary>
[ValueConversion(typeof(double), typeof(GridLength))]
public sealed class GridLengthConverter : IValueConverter {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is double d ? new GridLength(d, GridUnitType.Pixel) : new GridLength(200);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is GridLength gl ? gl.Value : 200d;
}
