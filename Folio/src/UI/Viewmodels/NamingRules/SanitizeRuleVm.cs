// src/UI/ViewModels/NamingRules/SanitizeRuleVm.cs

using Folio.Contracts.Organizing;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Editable wrapper for the sanitize rule. Carries no configurable state — place it
/// wherever in the chain suits your other rules (e.g. before a rule that collapses
/// repeated separators, so it cleans up what Sanitize leaves behind).
/// </summary>
public sealed class SanitizeRuleVm : RuleDefinitionVm {
    public SanitizeRuleVm(bool isEnabled = true) => IsEnabled = isEnabled;
    public override string Description => "Sanitize invalid characters";
    public override RuleDefinition ToDefinition() => new SanitizeRuleDefinition { IsEnabled = IsEnabled };
}
