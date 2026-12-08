// Folio.Plugins.Opds/OpdsSettingsView.xaml.cs

using System.Windows.Controls;
using System.Windows.Input;

namespace Folio.Plugins.Opds;

/// <summary>The Settings tab: catalogs with credentials and the download folder.</summary>
public partial class OpdsSettingsView {
    public OpdsSettingsView() => InitializeComponent();

    /// <summary>
    /// Selects the row on any mouse press inside it (arrow, text boxes, buttons),
    /// so Remove always acts on the row being edited.
    /// </summary>
    private void OnItemPreviewMouseDown(object sender, MouseButtonEventArgs e) {
        if (sender is ListBoxItem item)
            item.IsSelected = true;
    }
}
