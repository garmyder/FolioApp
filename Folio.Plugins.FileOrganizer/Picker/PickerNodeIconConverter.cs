// Folio.Plugins.FileOrganizer/Picker/PickerNodeIconConverter.cs

using System.Globalization;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using Folio.Contracts;

namespace Folio.Plugins.FileOrganizer.Picker;

/// <summary>
/// Converts a picker tree node to the icon shown on its tile: a fixed folder icon for
/// folders, or the book-format-specific icon (keyed by BookFormat, not file extension) for files.
/// </summary>
public sealed class PickerNodeIconConverter : IValueConverter {
    private static readonly BitmapImage FolderIcon = LoadIcon("Folder");

    private static readonly Dictionary<BookFormat, BitmapImage> FormatIcons = new() {
        [BookFormat.Fb2] = LoadIcon("Fb2"),
        [BookFormat.Epub] = LoadIcon("Epub"),
        [BookFormat.Pdf] = LoadIcon("Pdf"),
        [BookFormat.Mobi] = LoadIcon("Mobi"),
        [BookFormat.Azw] = LoadIcon("Azw3"),
        [BookFormat.Azw3] = LoadIcon("Azw3"),
        [BookFormat.Unknown] = LoadIcon("Unknown")
    };

    private static BitmapImage LoadIcon(string name) =>
        new(new Uri($"pack://application:,,,/Folio.Plugins.FileOrganizer;component/Assets/Icons/{name}.png"));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch {
        PickerFolderNode => FolderIcon,
        PickerFileNode file => FormatIcons.GetValueOrDefault(file.Book.Format, FormatIcons[BookFormat.Unknown]),
        _ => FormatIcons[BookFormat.Unknown]
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
