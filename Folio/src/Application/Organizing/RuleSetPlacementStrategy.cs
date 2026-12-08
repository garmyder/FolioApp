// src/Application/Organizing/RuleSetPlacementStrategy.cs

using System.IO;
using Folio.Contracts.Organizing;
using Folio.Core.Domain;
using Folio.Core.Interfaces;

namespace Folio.Application.Organizing;

/// <summary>
/// Places an incoming book by the user's renaming rules — the same rules, chains and collision
/// strategy the File Organizer preview uses. With no rule sets enabled it degrades to a flat
/// placement under the original file name.
/// </summary>
internal sealed class RuleSetPlacementStrategy(RenamingPlannerProvider plannerProvider) : IImportPlacementStrategy {
    /// <inheritdoc />
    public async Task<ImportPlacement> ResolveAsync(
        BookMetadata metadata, string sourceFileName, string libraryFolder, CancellationToken ct = default) {
        var planner = await plannerProvider.GetAsync(ct);

        // Archive entry names may carry folders; a new book has no folder yet, so only the name counts.
        var fileName = Path.GetFileName(sourceFileName);

        var plan = planner.Plan(
            NamingBookFactory.FromMetadata(metadata, fileName),
            fileName,
            PlanScope.Place,
            path => LibraryFiles.Exists(libraryFolder, path));

        return plan.Status switch {
            RenamingPreviewStatus.Error => throw new InvalidOperationException(plan.ErrorMessage),
            RenamingPreviewStatus.Skipped => throw new InvalidOperationException(
                $"\"{fileName}\" cannot be placed: a book with the target name already exists in the library (collision strategy: skip)."),
            _ => new ImportPlacement(
                Path.GetDirectoryName(plan.TargetPath!) ?? string.Empty,
                Path.GetFileName(plan.TargetPath!))
        };
    }
}
