// Folio.Plugins.FileOrganizer/RuleSets/CollisionStrategy.cs

namespace Folio.Contracts.Organizing;

/// <summary>
/// How to handle a target path that already exists when applying a rule set.
/// </summary>
public enum CollisionStrategy {
    Skip,
    Overwrite,
    AutoSuffix
}
