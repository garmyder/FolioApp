// src/Core/Interfaces/IOrganizerRulesStore.cs

using Folio.Contracts.Organizing;

namespace Folio.Core.Interfaces;

/// <summary>Persistent storage of the user's renaming rule sets, shared by all libraries.</summary>
public interface IOrganizerRulesStore {
    /// <summary>
    /// Current rules. The same instance is returned until something changes, so callers can use
    /// reference equality to detect a change (e.g. to invalidate a cache).
    /// </summary>
    Task<OrganizerRules> GetAsync(CancellationToken ct = default);

    /// <summary>Inserts a new rule set, or replaces the existing one with the same Id.</summary>
    Task SaveRuleSetAsync(RenamingRuleSet ruleSet, CancellationToken ct = default);

    Task DeleteRuleSetAsync(Guid id, CancellationToken ct = default);

    /// <summary>Applies a new execution order; sets missing from the list keep their order after the listed ones.</summary>
    Task ReorderAsync(IReadOnlyList<Guid> orderedIds, CancellationToken ct = default);

    Task SetCollisionStrategyAsync(CollisionStrategy strategy, CancellationToken ct = default);
}
