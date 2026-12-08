// Folio.Application.Organizing/Rules/RuleChain.cs

using Folio.Application.Organizing.Rules;

namespace Folio.Application.Organizing;

/// <summary>
/// Applies an ordered sequence of rules to a value, feeding each rule's output into the next.
/// Stops and surfaces the failure as soon as any rule in the chain fails.
/// </summary>
internal sealed class RuleChain(IReadOnlyList<IRenamingRule> rules) : IRenamingRule {
    public string Description => "Rule chain";

    public RuleResult Apply(RenamingContext context) {
        var current = context;

        foreach (var rule in rules) {
            var result = rule.Apply(current);
            if (!result.Success)
                return result;

            current = current.WithValue(result.Value);
        }

        return RuleResult.Ok(current.CurrentValue);
    }
}
