// src/Application/Organizing/Rules/PlaceholderTemplateRule.cs

using Folio.Naming;

namespace Folio.Application.Organizing.Rules;

/// <summary>
/// Substitutes placeholder tokens in a template using the current book's data.
/// Ignores the incoming current value — a template rule defines the value from scratch.
/// </summary>
internal sealed class PlaceholderTemplateRule(string template, NamingPlaceholders placeholders) : IRenamingRule {
    public string Description => $"Template: \"{template}\"";

    public RuleResult Apply(RenamingContext context) {
        try {
            return RuleResult.Ok(placeholders.Resolve(template, context.Book));
        } catch (PlaceholderResolutionException ex) {
            return RuleResult.Fail(context.CurrentValue, ex.Message);
        }
    }
}
