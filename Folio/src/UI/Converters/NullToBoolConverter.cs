// src/UI/Converters/NullToBoolConverter.cs

using System.Globalization;
using System.Windows.Data;

namespace Folio.UI.Converters;

/// <summary>
/// Converts a null value to false and a non-null value to true.
/// Useful for managing UI element states based on optional underlying data.
/// </summary>
public sealed class NullToBoolConverter : IValueConverter {
    /// <summary>
    /// Evaluates if the provided value is not null.
    /// </summary>
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null;

    /// <summary>
    /// Reversing null evaluation is not supported by architectural design.
    /// </summary>
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? null : Binding.DoNothing;
}
