// Folio.Plugins.FileOrganizer/RuleSets/RenamingRuleSet.cs

namespace Folio.Contracts.Organizing;

/// <summary>
/// A named, user-configurable pair of renaming rule chains (folder path and file name)
/// plus the collision strategy to apply when a target path already exists.
/// </summary>
public sealed record RenamingRuleSet {
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public bool IsEnabled { get; init; } = true;
    public IReadOnlyList<RuleDefinition> FolderPathRules { get; init; } = [];
    public IReadOnlyList<RuleDefinition> FileNameRules { get; init; } = [];
}
