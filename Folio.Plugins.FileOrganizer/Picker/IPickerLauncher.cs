// Folio.Plugins.FileOrganizer/Picker/IPickerLauncher.cs

using System.Windows;

namespace Folio.Plugins.FileOrganizer.Picker;

/// <summary>
/// Opens the object picker dialog and returns the nodes the user selected, or null if cancelled.
/// </summary>
public interface IPickerLauncher {
    Task<IReadOnlyList<PickerNode>?> PickAsync(Window owner, CancellationToken ct = default);
}
