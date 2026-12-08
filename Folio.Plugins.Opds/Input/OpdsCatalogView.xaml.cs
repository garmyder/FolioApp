// Folio.Plugins.Opds/OpdsCatalogView.xaml.cs

using System.Windows.Input;

namespace Folio.Plugins.Opds;

/// <summary>The Catalog tab: browsing an OPDS catalog.</summary>
public partial class OpdsCatalogView {
    public OpdsCatalogView() => InitializeComponent();

    private void OnItemDoubleClick(object sender, MouseButtonEventArgs e) {
        if (DataContext is OpdsCatalogVm vm && vm.ActivateSelectedCommand.CanExecute(null))
            vm.ActivateSelectedCommand.Execute(null);
    }
}
