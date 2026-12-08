// Folio.Application.Organizing/Rules/TruncateRule.cs

using Folio.Application.Organizing.Rules;

namespace Folio.Application.Organizing;

/// <summary>
/// Truncates the current value to a maximum length, optionally appending a marker suffix.
/// </summary>
internal sealed class TruncateRule(int maxLength, string suffix = "") : IRenamingRule {
    public string Description => $"Truncate to {maxLength} chars";

    public RuleResult Apply(RenamingContext context) {
        if (context.CurrentValue.Length <= maxLength)
            return RuleResult.Ok(context.CurrentValue);

        var cutLength = Math.Max(0, maxLength - suffix.Length);
        return RuleResult.Ok(context.CurrentValue[..cutLength] + suffix);
    }
}
