// src/UI/Views/NamingRules/RuleChainEditorView.xaml.cs

using System.Windows;
using Folio.UI.ViewModels.NamingRules;

namespace Folio.UI.Views.NamingRules;

public partial class RuleChainEditorView {
    public RuleChainEditorView() {
        InitializeComponent();
    }

    private void OnAddClick(object sender, RoutedEventArgs e) {
        if (DataContext is RuleChainEditorVm vm && NewRuleTypeCombo.SelectedItem is RuleTypeKind kind)
            vm.AddRuleCommand.Execute(kind);
    }
}
