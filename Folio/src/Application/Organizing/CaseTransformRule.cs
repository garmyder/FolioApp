// Folio.Application.Organizing/Rules/CaseTransformRule.cs

using System.Globalization;
using Folio.Application.Organizing.Rules;
using Folio.Contracts.Organizing;

namespace Folio.Application.Organizing;

/// <summary>
/// Converts the current value to upper, lower, or title case.
/// </summary>
internal sealed class CaseTransformRule(CaseTransform transform) : IRenamingRule {
    public string Description => $"Case transform: {transform}";

    public RuleResult Apply(RenamingContext context) {
        var value = transform switch {
            CaseTransform.Upper => context.CurrentValue.ToUpperInvariant(),
            CaseTransform.Lower => context.CurrentValue.ToLowerInvariant(),
            CaseTransform.Title => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(context.CurrentValue.ToLowerInvariant()),
            _ => context.CurrentValue
        };

        return RuleResult.Ok(value);
    }
}
