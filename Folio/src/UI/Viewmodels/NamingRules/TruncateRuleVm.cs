// src/UI/ViewModels/NamingRules/TruncateRuleVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.Organizing;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Editable wrapper for a rule that truncates the value to a maximum length.
/// </summary>
public sealed partial class TruncateRuleVm : RuleDefinitionVm {
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Description))]
    private int _maxLength;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Description))]
    private string _suffix;

    public TruncateRuleVm(int maxLength = 100, string suffix = "", bool isEnabled = true) {
        _maxLength = maxLength;
        _suffix = suffix;
        IsEnabled = isEnabled;
    }

    public override string Description => $"Truncate to {MaxLength} chars";

    public override RuleDefinition ToDefinition() => new TruncateRuleDefinition(MaxLength, Suffix) { IsEnabled = IsEnabled };
}
