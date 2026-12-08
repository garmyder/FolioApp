// src/Application/Organizing/RenamingPlannerProvider.cs

using Folio.Application.Organizing.Rules;
using Folio.Contracts.Organizing;
using Folio.Core.Interfaces;

namespace Folio.Application.Organizing;

/// <summary>
/// Hands out a <see cref="RenamingPlanner"/> built from the stored rules, rebuilding it only
/// when the rules change (compiling the rule chains is not free, and import asks per file).
/// </summary>
internal sealed class RenamingPlannerProvider(IOrganizerRulesStore store, IRenamingRuleFactory ruleFactory) {
    private sealed record Cached(Contracts.Organizing.OrganizerRules Rules, RenamingPlanner Planner);

    private Cached? _cached;

    public async Task<RenamingPlanner> GetAsync(CancellationToken ct = default) {
        var rules = await store.GetAsync(ct);

        // The store returns the same instance until a rule changes, so reference equality is a safe key.
        if (_cached is { } cached && ReferenceEquals(cached.Rules, rules))
            return cached.Planner;

        // Stored order is execution order; disabled sets are skipped.
        var enabled = rules.RuleSets.Where(rs => rs.IsEnabled).ToList();

        // Overwriting would replace another book's file and leave two records on one path,
        // so it is never done: an overwrite strategy behaves like skip.
        var strategy = rules.CollisionStrategy is CollisionStrategy.Overwrite
            ? CollisionStrategy.Skip
            : rules.CollisionStrategy;

        var planner = new RenamingPlanner(
            ruleFactory.CreateFolderPathChain(enabled.SelectMany(rs => rs.FolderPathRules)),
            ruleFactory.CreateFileNameChain(enabled.SelectMany(rs => rs.FileNameRules)),
            strategy);

        _cached = new Cached(rules, planner);
        return planner;
    }
}
