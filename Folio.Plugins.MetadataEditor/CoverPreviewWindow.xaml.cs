// Folio.Plugins.MetadataEditor/CoverPreviewWindow.xaml.cs

namespace Folio.Plugins.MetadataEditor;

public partial class CoverPreviewWindow {
    private readonly CoverPreviewVm _vm;

    public CoverPreviewWindow(CoverPreviewVm vm) {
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
