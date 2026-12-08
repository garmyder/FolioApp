// src/UI/Views/AboutWindow.xaml.cs

using Folio.UI.ViewModels;

namespace Folio.UI.Views;

public partial class AboutWindow {
    public AboutWindow(AboutWindowVm vm) {
        InitializeComponent();
        DataContext = vm;
        Loaded += async (_, _) => await vm.LoadAsync();
    }
}
