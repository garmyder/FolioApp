// src/UI/ViewModels/NamingRules/RuleDefinitionVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.Organizing;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Editable view-model wrapper for a single renaming rule definition. Concrete
/// subclasses expose the type-specific properties bound by the rule editor UI.
/// </summary>
public abstract partial class RuleDefinitionVm : ObservableObject {
    [ObservableProperty] private bool _isEnabled = true;

    /// <summary>
    /// Human-readable summary shown in the rule chain list, reflecting current property values.
    /// </summary>
    public abstract string Description { get; }

    /// <summary>
    /// Builds the immutable, serializable definition from the current property values.
    /// </summary>
    public abstract RuleDefinition ToDefinition();
}
