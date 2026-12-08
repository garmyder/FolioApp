// src/UI/ViewModels/NamingRules/RegexReplaceRuleVm.cs

using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.Organizing;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Editable wrapper for a regex-based find-and-replace rule, with live pattern validation.
/// </summary>
public sealed partial class RegexReplaceRuleVm : RuleDefinitionVm {
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Description))]
    private string _pattern;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Description))]
    private string _replacement;

    [ObservableProperty] private bool _isPatternValid = true;
    [ObservableProperty] private string? _patternError;

    public RegexReplaceRuleVm(string pattern = "", string replacement = "", bool isEnabled = true) {
        _pattern = pattern;
        _replacement = replacement;
        IsEnabled = isEnabled;
        ValidatePattern();
    }

    public override string Description => $"Regex replace: \"{Pattern}\" -> \"{Replacement}\"";

    partial void OnPatternChanged(string value) => ValidatePattern();

    private void ValidatePattern() {
        try {
            _ = new Regex(Pattern);
            IsPatternValid = true;
            PatternError = null;
        } catch (ArgumentException ex) {
            IsPatternValid = false;
            PatternError = ex.Message;
        }
    }

    public override RuleDefinition ToDefinition() => new RegexReplaceRuleDefinition(Pattern, Replacement) { IsEnabled = IsEnabled };
}
