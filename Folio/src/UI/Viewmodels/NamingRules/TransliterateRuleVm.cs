// src/UI/ViewModels/NamingRules/TransliterateRuleVm.cs

using Folio.Contracts.Organizing;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Editable wrapper for the transliteration rule. Carries no configurable state.
/// </summary>
public sealed class TransliterateRuleVm : RuleDefinitionVm {
    public TransliterateRuleVm(bool isEnabled = true) => IsEnabled = isEnabled;
    public override string Description => "Transliterate";
    public override RuleDefinition ToDefinition() => new TransliterateRuleDefinition { IsEnabled = IsEnabled };
}
