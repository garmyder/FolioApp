// Folio.Plugins.FileOrganizer/Preview/Vm/ApplyOutcomeConverters.cs

using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using Folio.Plugins.FileOrganizer.Apply;

namespace Folio.Plugins.FileOrganizer.Preview.Vm;

/// <summary>
/// Converts an Apply outcome to a glyph: a check mark for success, an X for failure,
/// nothing before Apply has run or for skipped entries.
/// </summary>
public sealed class ApplyOutcomeIconConverter : IValueConverter {
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch {
        ApplyOutcomeStatus.Success => "✓",
        ApplyOutcomeStatus.Failed => "✕",
        _ => string.Empty
    };

    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// Converts an Apply outcome to its display color: blue for success, red for failure.
/// </summary>
public sealed class ApplyOutcomeColorConverter : IValueConverter {
    private static readonly SolidColorBrush SuccessBrush = new(Colors.RoyalBlue);
    private static readonly SolidColorBrush FailedBrush = new(Colors.Red);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch {
        ApplyOutcomeStatus.Success => SuccessBrush,
        ApplyOutcomeStatus.Failed => FailedBrush,
        _ => Brushes.Transparent
    };

    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
