// src/UI/Converters/EnumToBoolConverter.cs

using System.Globalization;
using System.Windows.Data;

namespace Folio.UI.Converters;

/// <summary>
/// Converts an enum value to <c>bool</c> for use with RadioButton.IsChecked.
/// ConverterParameter must match the enum member name (e.g. "Recreate", "Update").
/// </summary>
[ValueConversion(typeof(Enum), typeof(bool))]
public sealed class EnumToBoolConverter : IValueConverter {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value?.ToString() == parameter?.ToString();

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) {
        if (parameter is null)
            return Binding.DoNothing;

        if (targetType.IsGenericType &&
            targetType.GetGenericTypeDefinition() == typeof(Nullable<>)) {
            targetType = Nullable.GetUnderlyingType(targetType)!;
        }

        if (!targetType.IsEnum)
            return Binding.DoNothing;

        return value is true ? Enum.Parse(targetType, parameter.ToString()!) : Binding.DoNothing;
    }
}
