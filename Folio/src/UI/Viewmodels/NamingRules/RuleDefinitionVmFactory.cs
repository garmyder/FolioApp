// src/UI/ViewModels/NamingRules/RuleDefinitionVmFactory.cs

using Folio.Application.Organizing;
using Folio.Contracts.Organizing;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Default <see cref="IRuleDefinitionVmFactory"/> implementation. Offers the placeholder tokens of
/// the host's rule engine to template rules, so the editor and the engine can never disagree.
/// </summary>
internal sealed class RuleDefinitionVmFactory(NamingPlaceholders placeholders) : IRuleDefinitionVmFactory {
    public RuleDefinitionVm FromDefinition(RuleDefinition definition) => definition switch {
        RegexReplaceRuleDefinition d => new RegexReplaceRuleVm(d.Pattern, d.Replacement, d.IsEnabled),
        PlaceholderTemplateRuleDefinition d => new PlaceholderTemplateRuleVm(d.Template, placeholders.Tokens, d.IsEnabled),
        CaseTransformRuleDefinition d => new CaseTransformRuleVm(d.Transform, d.IsEnabled),
        TruncateRuleDefinition d => new TruncateRuleVm(d.MaxLength, d.Suffix, d.IsEnabled),
        TransliterateRuleDefinition d => new TransliterateRuleVm(d.IsEnabled),
        SanitizeRuleDefinition d => new SanitizeRuleVm(d.IsEnabled),
        _ => throw new NotSupportedException($"Unknown rule definition type: {definition.GetType().Name}")
    };

    public RuleDefinitionVm CreateNew(RuleTypeKind kind) => kind switch {
        RuleTypeKind.RegexReplace => new RegexReplaceRuleVm(),
        RuleTypeKind.PlaceholderTemplate => new PlaceholderTemplateRuleVm(availableTokens: placeholders.Tokens),
        RuleTypeKind.CaseTransform => new CaseTransformRuleVm(),
        RuleTypeKind.Truncate => new TruncateRuleVm(),
        RuleTypeKind.Transliterate => new TransliterateRuleVm(),
        RuleTypeKind.Sanitize => new SanitizeRuleVm(),
        _ => throw new NotSupportedException($"Unknown rule type kind: {kind}")
    };
}
