// Folio.Plugins.FileOrganizer/Apply/IRenamingApplyService.cs

using Folio.Plugins.FileOrganizer.Preview;

namespace Folio.Plugins.FileOrganizer.Apply;

/// <summary>
/// Executes a user-approved renaming preview plan against the file system.
/// </summary>
public interface IRenamingApplyService {
    Task<IReadOnlyList<RenamingApplyOutcome>> ApplyAsync(IReadOnlyList<RenamingPreviewEntry> approvedEntries, CancellationToken ct = default);
}
