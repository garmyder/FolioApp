// src/UI/Views/RatingMenuBuilder.cs

using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Folio.UI.ViewModels;

namespace Folio.UI.Views;

/// <summary>
/// Builds the "Rating" submenu shared by the authors and books context menus:
/// one icon item per level (best first), a separator and a "Clear rating" item.
/// </summary>
public static class RatingMenuBuilder {
    private const double IconSize = 16;

    /// <summary>
    /// Fills <paramref name="target"/> from <paramref name="set"/>. <paramref name="bind"/> wires the action of
    /// each item (a click handler or a command); the "Clear rating" item receives the unrated entry.
    /// </summary>
    public static void Populate<TRating>(
        ItemsControl target,
        RatingPresentationSet<TRating> set,
        Action<MenuItem, RatingEntry<TRating>> bind) where TRating : struct, Enum {
        foreach (var entry in set.Levels)
            target.Items.Add(CreateItem(entry.Label, entry, bind));

        target.Items.Add(new Separator());
        target.Items.Add(CreateItem("Clear rating", set.NotRated, bind));
    }

    private static MenuItem CreateItem<TRating>(
        string header, RatingEntry<TRating> entry, Action<MenuItem, RatingEntry<TRating>> bind)
        where TRating : struct, Enum {
        var item = new MenuItem {
            Header = header,
            Icon = new Image { Source = new BitmapImage(new Uri(entry.IconUri)), Width = IconSize, Height = IconSize }
        };
        bind(item, entry);
        return item;
    }
}
