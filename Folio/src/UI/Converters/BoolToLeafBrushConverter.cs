// src/UI/Converters/BoolToLeafBrushConverter.cs

using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Folio.UI.Converters;

/// <summary>
/// Converts a boolean IsLeaf flag to a foreground brush.
/// True (leaf node — selectable) → ControlText (normal black).
/// False (parent node — grouping only) → Gray.
/// </summary>
[ValueConversion(typeof(bool), typeof(Brush))]
public sealed class BoolToLeafBrushConverter : IValueConverter {
    private static readonly SolidColorBrush LeafBrush =
        new(SystemColors.ControlTextColor);

    private static readonly SolidColorBrush ParentBrush =
        new(Color.FromRgb(0x75, 0x75, 0x75)); // #757575

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? LeafBrush : ParentBrush;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
