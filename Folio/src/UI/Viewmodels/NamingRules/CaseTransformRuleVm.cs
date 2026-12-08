// src/UI/ViewModels/NamingRules/CaseTransformRuleVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.Organizing;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Editable wrapper for a case-transform rule (upper, lower, or title case).
/// </summary>
public sealed partial class CaseTransformRuleVm : RuleDefinitionVm {
    /// <summary>
    /// Values available for binding a case-transform selector.
    /// </summary>
    private static readonly IReadOnlyList<CaseTransform> _availableTransforms = Enum.GetValues<CaseTransform>();
    public IReadOnlyList<CaseTransform> AvailableTransforms => _availableTransforms;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Description))]
    private CaseTransform _transform;

    public CaseTransformRuleVm(CaseTransform transform = CaseTransform.Title, bool isEnabled = true) {
        _transform = transform;
        IsEnabled = isEnabled;
    }

    public override string Description => $"Case transform: {Transform}";

    public override RuleDefinition ToDefinition() => new CaseTransformRuleDefinition(Transform) { IsEnabled = IsEnabled };
}
