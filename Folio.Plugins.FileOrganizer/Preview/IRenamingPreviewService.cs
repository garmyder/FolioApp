// Folio.Plugins.FileOrganizer/Preview/IRenamingPreviewService.cs

using Folio.Plugins.FileOrganizer.Picker;

namespace Folio.Plugins.FileOrganizer.Preview;

/// <summary>
/// Previews the effect of the host's enabled rule sets on a heterogeneous selection of files and
/// folders — collision-resolved and groupable — without touching the disk.
/// </summary>
public interface IRenamingPreviewService {
    Task<IReadOnlyList<RenamingPreviewGroup>> GeneratePreviewAsync(
        IReadOnlyList<PickerNode> selectedNodes, CancellationToken ct = default);
}
