// src/UI/ViewModels/NamingRules/IRuleDefinitionVmFactory.cs

using Folio.Contracts.Organizing;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Converts between serializable rule definitions and their editable view-model wrappers.
/// </summary>
public interface IRuleDefinitionVmFactory {
    RuleDefinitionVm FromDefinition(RuleDefinition definition);
    RuleDefinitionVm CreateNew(RuleTypeKind kind);
}
