// src/Application/Organizing/RenamingPlanner.cs

using System.IO;
using Folio.Application.Organizing.Rules;
using Folio.Contracts.Organizing;

namespace Folio.Application.Organizing;

/// <summary>
/// Turns a book and its current path into a planned target path: runs the combined rule chains,
/// validates the result and resolves collisions. Pure — whether a path is taken is decided by
/// the caller-supplied predicate, so preview and import share this logic and differ only in
/// what they consider occupied.
/// </summary>
internal sealed class RenamingPlanner(IRenamingRule folderChain, IRenamingRule fileNameChain, CollisionStrategy strategy) {
    private static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars();

    /// <param name="book">The book as seen by the rules.</param>
    /// <param name="currentPath">Logical path relative to the library root: <c>folder\fileName.ext</c>.</param>
    /// <param name="scope">Which part of the path the rules may change.</param>
    /// <param name="isOccupied">Tells whether a candidate relative path is already taken.</param>
    public PlanEntry Plan(NamingBook book, string currentPath, PlanScope scope, Func<string, bool> isOccupied) {
        var currentFolder = Path.GetDirectoryName(currentPath) ?? string.Empty;
        var currentName = Path.GetFileNameWithoutExtension(currentPath);

        // A chain outside the scope passes its segment through unchanged, with no sanitize
        // step: it is already a valid path.
        var folderResult = scope is PlanScope.FileName
            ? RuleResult.Ok(currentFolder)
            : folderChain.Apply(new RenamingContext(currentFolder, book));
        if (!folderResult.Success)
            return Error(currentPath, folderResult.Error!);

        var nameResult = scope is PlanScope.FolderPath
            ? RuleResult.Ok(currentName)
            : fileNameChain.Apply(new RenamingContext(currentName, book));
        if (!nameResult.Success)
            return Error(currentPath, nameResult.Error!);

        if (string.IsNullOrWhiteSpace(nameResult.Value))
            return Error(currentPath, "The file name rules produced an empty name.");

        var targetPath = Path.Combine(folderResult.Value, nameResult.Value + Path.GetExtension(currentPath));

        if (ContainsInvalidCharacters(targetPath))
            return Error(currentPath,
                $"Result still contains characters invalid for the file system: \"{targetPath}\" — add a Sanitize rule to your chain.");

        return scope is not PlanScope.Place && string.Equals(targetPath, currentPath, StringComparison.OrdinalIgnoreCase)
            ? new PlanEntry(currentPath, currentPath, RenamingPreviewStatus.NoChange)
            : ResolveCollision(currentPath, targetPath, isOccupied);
    }

    private PlanEntry ResolveCollision(string currentPath, string targetPath, Func<string, bool> isOccupied) {
        if (!isOccupied(targetPath))
            return new PlanEntry(currentPath, targetPath, RenamingPreviewStatus.WillApply);

        return strategy switch {
            CollisionStrategy.Overwrite => new PlanEntry(currentPath, targetPath, RenamingPreviewStatus.WillOverwrite),
            CollisionStrategy.Skip => new PlanEntry(currentPath, null, RenamingPreviewStatus.Skipped),
            CollisionStrategy.AutoSuffix => AutoSuffix(currentPath, targetPath, isOccupied),
            _ => throw new NotSupportedException($"Unknown collision strategy: {strategy}")
        };
    }

    private static PlanEntry AutoSuffix(string currentPath, string targetPath, Func<string, bool> isOccupied) {
        var directory = Path.GetDirectoryName(targetPath) ?? string.Empty;
        var nameWithoutExtension = Path.GetFileNameWithoutExtension(targetPath);
        var extension = Path.GetExtension(targetPath);

        var suffix = 1;
        string candidate;
        do {
            candidate = Path.Combine(directory, $"{nameWithoutExtension} ({suffix++}){extension}");
        } while (isOccupied(candidate));

        return new PlanEntry(currentPath, candidate, RenamingPreviewStatus.WillApply);
    }

    private static bool ContainsInvalidCharacters(string path) =>
        path.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries)
            .Any(segment => segment.IndexOfAny(InvalidFileNameChars) >= 0);

    private static PlanEntry Error(string currentPath, string message) =>
        new(currentPath, null, RenamingPreviewStatus.Error, message);
}
