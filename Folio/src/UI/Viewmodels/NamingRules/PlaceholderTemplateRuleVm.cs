// src/UI/ViewModels/NamingRules/PlaceholderTemplateRuleVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.Organizing;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Editable wrapper for a placeholder-template rule (e.g. "{AuthorName}\{Title}").
/// </summary>
public sealed partial class PlaceholderTemplateRuleVm : RuleDefinitionVm {
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Description))]
    private string _template;

    public IReadOnlyList<string> AvailableTokens { get; }

    public PlaceholderTemplateRuleVm(string template = "", IReadOnlyList<string>? availableTokens = null, bool isEnabled = true) {
        _template = template;
        AvailableTokens = availableTokens ?? [];
        IsEnabled = isEnabled;
    }

    public override string Description => $"Template: \"{Template}\"";
    public override RuleDefinition ToDefinition() => new PlaceholderTemplateRuleDefinition(Template) { IsEnabled = IsEnabled };
}
