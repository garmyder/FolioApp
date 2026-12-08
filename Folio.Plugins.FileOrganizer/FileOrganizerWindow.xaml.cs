// Folio.Plugins.FileOrganizer/FileOrganizerWindow.xaml.cs

using System.Windows;
using Folio.PluginApi;
using Folio.Plugins.FileOrganizer.Apply;
using Folio.Plugins.FileOrganizer.Picker;
using Folio.Plugins.FileOrganizer.Preview;
using Folio.Plugins.FileOrganizer.Processing.Vm;

namespace Folio.Plugins.FileOrganizer;

public partial class FileOrganizerWindow {
    public FileOrganizerWindow(ProcessingTabVm vm) {
        InitializeComponent();
        DataContext = vm;
        WindowCenteringHelper.CenterOverOwnerOnLoad(this);
    }

    public static Task ShowAsync(
        Window owner,
        IPickerLauncher pickerLauncher,
        IRenamingPreviewService previewService,
        IRenamingApplyService applyService,
        IOrganizerApi organizer) {
        var vm = new ProcessingTabVm(pickerLauncher, previewService, applyService, organizer);

        var window = new FileOrganizerWindow(vm) { Owner = owner };
        window.ShowDialog();

        return Task.CompletedTask;
    }
}
