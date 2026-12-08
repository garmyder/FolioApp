// Folio.Contracts/Organizing/OrganizerRules.cs

namespace Folio.Contracts.Organizing;

/// <summary>The user's renaming rule sets in execution order, plus the collision strategy for all runs.</summary>
public sealed record OrganizerRules(IReadOnlyList<RenamingRuleSet> RuleSets, CollisionStrategy CollisionStrategy) {
    public static OrganizerRules Empty { get; } = new([], CollisionStrategy.Skip);
}
