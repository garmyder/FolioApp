// src/UI/Views/NamingRules/RuleSetEditorWindow.xaml.cs

using Folio.UI.ViewModels.NamingRules;

namespace Folio.UI.Views.NamingRules;

public partial class RuleSetEditorWindow {
    private readonly RuleSetEditorVm _vm;

    public RuleSetEditorWindow(RuleSetEditorVm vm) {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        vm.CloseRequested += OnCloseRequested;
    }

    private void OnCloseRequested() {
        DialogResult = _vm.Confirmed;
        Close();
    }
}
