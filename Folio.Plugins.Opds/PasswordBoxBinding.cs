// Folio.Plugins.Opds/PasswordBoxBinding.cs

using System.Windows;
using System.Windows.Controls;

namespace Folio.Plugins.Opds;

/// <summary>
/// Makes PasswordBox.Password bindable (the control does not expose it as a dependency property).
/// The binding is two-way: the box shows the source value when it is created and writes typed text back.
/// </summary>
public static class PasswordBoxBinding {
    // The default is null on purpose: a source value of "" must count as a change,
    // otherwise the callback never runs and the box would not start writing back.
    public static readonly DependencyProperty PasswordProperty = DependencyProperty.RegisterAttached(
        "Password", typeof(string), typeof(PasswordBoxBinding),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnPasswordChanged));

    // Set while the box itself is writing to the source, so that change is not echoed back into the box.
    private static readonly DependencyProperty IsUpdatingProperty =
        DependencyProperty.RegisterAttached("IsUpdating", typeof(bool), typeof(PasswordBoxBinding));

    public static string? GetPassword(DependencyObject d) => (string?)d.GetValue(PasswordProperty);

    public static void SetPassword(DependencyObject d, string? value) => d.SetValue(PasswordProperty, value);

    // Source -> box: shows the bound value and makes sure typed text is reported back.
    private static void OnPasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) {
        if (d is not PasswordBox box) return;

        box.PasswordChanged -= OnBoxPasswordChanged;
        box.PasswordChanged += OnBoxPasswordChanged;

        if (!(bool)box.GetValue(IsUpdatingProperty))
            box.Password = (string?)e.NewValue ?? string.Empty;
    }

    // Box -> source: copies the typed text to the bound property.
    private static void OnBoxPasswordChanged(object sender, RoutedEventArgs e) {
        var box = (PasswordBox)sender;

        box.SetValue(IsUpdatingProperty, true);
        SetPassword(box, box.Password);
        box.SetValue(IsUpdatingProperty, false);
    }
}
