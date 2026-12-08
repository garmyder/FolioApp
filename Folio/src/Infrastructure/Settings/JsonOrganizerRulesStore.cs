// src/Infrastructure/Settings/JsonOrganizerRulesStore.cs

using System.IO;
using Folio.Contracts.Organizing;
using Folio.Core.Interfaces;
using Folio.Core.Settings;

namespace Folio.Infrastructure.Settings;

/// <summary>
/// Persists the renaming rule sets to a JSON file shared across all libraries. Kept in memory
/// after the first read; every change is written through and replaces the cached instance.
/// </summary>
internal sealed class JsonOrganizerRulesStore(string? filePath = null) : IOrganizerRulesStore {
    private readonly SemaphoreSlim _lock = new(1, 1);

    // Next to the genre extensions file, which is already the app's place for shared user data.
    private readonly string _filePath = filePath
        ?? Path.Combine(Path.GetDirectoryName(AppPaths.GenreExtensionsFile)!, "organizer-rules.json");

    private OrganizerRules? _cache;

    /// <inheritdoc />
    public async Task<OrganizerRules> GetAsync(CancellationToken ct = default) {
        await _lock.WaitAsync(ct);
        try {
            return _cache ??= await ReadAsync(ct);
        } finally {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public Task SaveRuleSetAsync(RenamingRuleSet ruleSet, CancellationToken ct = default) =>
        UpdateAsync(rules => {
            var index = rules.RuleSets.ToList().FindIndex(r => r.Id == ruleSet.Id);

            IReadOnlyList<RenamingRuleSet> updated = index >= 0
                ? [.. rules.RuleSets.Select((r, i) => i == index ? ruleSet : r)]
                : [.. rules.RuleSets, ruleSet];

            return rules with { RuleSets = updated };
        }, ct);

    /// <inheritdoc />
    public Task DeleteRuleSetAsync(Guid id, CancellationToken ct = default) =>
        UpdateAsync(rules => rules with { RuleSets = [.. rules.RuleSets.Where(r => r.Id != id)] }, ct);

    /// <inheritdoc />
    public Task ReorderAsync(IReadOnlyList<Guid> orderedIds, CancellationToken ct = default) =>
        UpdateAsync(rules => {
            var byId = rules.RuleSets.ToDictionary(rs => rs.Id);
            var listed = orderedIds.Distinct().Where(byId.ContainsKey).ToList();
            var listedSet = listed.ToHashSet();

            return rules with {
                RuleSets = [.. listed.Select(id => byId[id]), .. rules.RuleSets.Where(rs => !listedSet.Contains(rs.Id))]
            };
        }, ct);

    /// <inheritdoc />
    public Task SetCollisionStrategyAsync(CollisionStrategy strategy, CancellationToken ct = default) =>
        UpdateAsync(rules => rules with { CollisionStrategy = strategy }, ct);

    private async Task UpdateAsync(Func<OrganizerRules, OrganizerRules> change, CancellationToken ct) {
        await _lock.WaitAsync(ct);
        try {
            var updated = change(_cache ??= await ReadAsync(ct));
            await WriteAsync(updated, ct);
            _cache = updated; // a new instance, so consumers caching by reference see the change
        } finally {
            _lock.Release();
        }
    }

    private async Task<OrganizerRules> ReadAsync(CancellationToken ct) =>
        await JsonFileStorage.ReadAsync<OrganizerRules>(_filePath, ct) ?? OrganizerRules.Empty;

    private Task WriteAsync(OrganizerRules rules, CancellationToken ct) =>
        JsonFileStorage.WriteAsync(_filePath, rules, ct);
}
