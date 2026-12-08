// src/UI/Views/NamingRules/NamingRulesWindow.xaml.cs

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Folio.Contracts.Organizing;
using Folio.UI.ViewModels.NamingRules;

namespace Folio.UI.Views.NamingRules;

public partial class NamingRulesWindow {
    public NamingRulesWindow(NamingRulesVm vm) {
        InitializeComponent();
        DataContext = vm;

        // Load happens explicitly on window open.
        Loaded += async (_, _) => await vm.LoadAsync();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void OnRuleSetDoubleClick(object sender, MouseButtonEventArgs e) {
        if (DataContext is not NamingRulesVm vm) return;

        if (vm.RuleSetList.EditRuleSetCommand.CanExecute(this))
            vm.RuleSetList.EditRuleSetCommand.Execute(this);
    }

    private async void OnRuleSetEnabledChanged(object sender, RoutedEventArgs e) {
        if (sender is not CheckBox { DataContext: RenamingRuleSet ruleSet } checkBox) return;
        if (DataContext is not NamingRulesVm vm) return;

        // The binding itself raises Checked/Unchecked while the list is built; only a real
        // change by the user may be saved, or every reload would rewrite the rules file.
        if (checkBox.IsChecked == ruleSet.IsEnabled) return;

        await vm.RuleSetList.SetEnabledAsync(ruleSet, checkBox.IsChecked == true);
    }
}
