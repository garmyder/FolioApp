// Folio.PluginApi/PlaceholderMenu.cs

using System.Windows;
using System.Windows.Controls;

namespace Folio.PluginApi;

/// <summary>
/// Attached behavior that replaces a <see cref="TextBox"/> context menu with a list of placeholder
/// tokens; choosing one inserts it at the caret (replacing the selection).
/// </summary>
/// <example>
/// <c>&lt;TextBox api:PlaceholderMenu.Tokens="{Binding PlaceholderTokens}" /&gt;</c>
/// </example>
public static class PlaceholderMenu {
    public static readonly DependencyProperty TokensProperty = DependencyProperty.RegisterAttached(
        "Tokens",
        typeof(IEnumerable<string>),
        typeof(PlaceholderMenu),
        new PropertyMetadata(null, OnTokensChanged));

    public static IEnumerable<string>? GetTokens(DependencyObject element) =>
        (IEnumerable<string>?)element.GetValue(TokensProperty);

    public static void SetTokens(DependencyObject element, IEnumerable<string>? value) =>
        element.SetValue(TokensProperty, value);

    private static void OnTokensChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) {
        if (d is not TextBox textBox) return;

        textBox.ContextMenu = e.NewValue is IEnumerable<string> tokens ? BuildMenu(textBox, tokens) : null;
    }

    private static ContextMenu BuildMenu(TextBox textBox, IEnumerable<string> tokens) {
        var menu = new ContextMenu();

        foreach (var token in tokens) {
            var item = new MenuItem { Header = $"Insert {token}" };
            item.Click += (_, _) => Insert(textBox, token);
            menu.Items.Add(item);
        }

        return menu;
    }

    // SelectedText keeps the undo stack intact; the caret ends right after the inserted token.
    private static void Insert(TextBox textBox, string token) {
        var start = textBox.SelectionStart;
        textBox.SelectedText = token;
        textBox.CaretIndex = start + token.Length;
        textBox.Focus();
    }
}
