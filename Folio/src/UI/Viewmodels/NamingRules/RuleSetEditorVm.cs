// src/UI/ViewModels/NamingRules/RuleSetEditorVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Contracts.Organizing;
using Folio.Core.Interfaces;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Editable view-model for a single renaming rule set: name and the folder-path and
/// file-name rule chains. Enabled/disabled state is toggled from the rule set list
/// directly — this editor only preserves whatever value was already set there.
/// </summary>
public sealed partial class RuleSetEditorVm : ObservableObject {
    private readonly IOrganizerRulesStore _store;
    private Guid _id;
    private bool _isEnabled = true;

    [ObservableProperty] private string _name = string.Empty;

    public RuleChainEditorVm FolderPathRules { get; }
    public RuleChainEditorVm FileNameRules { get; }

    public bool Confirmed { get; private set; }
    public event Action? CloseRequested;

    public RuleSetEditorVm(IOrganizerRulesStore store, IRuleDefinitionVmFactory vmFactory) {
        _store = store;
        FolderPathRules = new RuleChainEditorVm(vmFactory);
        FileNameRules = new RuleChainEditorVm(vmFactory);
    }

    /// <summary>
    /// Loads an existing rule set for editing, or initializes a new one when ruleSetId is null.
    /// </summary>
    public async Task LoadAsync(Guid? ruleSetId, CancellationToken ct = default) {
        if (ruleSetId is null) {
            _id = Guid.NewGuid();
            _isEnabled = true;
            Name = string.Empty;
            FolderPathRules.LoadFrom([]);
            FileNameRules.LoadFrom([]);
            return;
        }

        var ruleSet = (await _store.GetAsync(ct)).RuleSets.FirstOrDefault(r => r.Id == ruleSetId.Value)
                      ?? throw new InvalidOperationException($"Rule set {ruleSetId} not found.");

        _id = ruleSet.Id;
        _isEnabled = ruleSet.IsEnabled;
        Name = ruleSet.Name;
        FolderPathRules.LoadFrom(ruleSet.FolderPathRules);
        FileNameRules.LoadFrom(ruleSet.FileNameRules);
    }

    [RelayCommand]
    private async Task Save() {
        var ruleSet = new RenamingRuleSet {
            Id = _id,
            Name = ResolveEffectiveName(),
            IsEnabled = _isEnabled,
            FolderPathRules = FolderPathRules.ToDefinitions(),
            FileNameRules = FileNameRules.ToDefinitions()
        };

        await _store.SaveRuleSetAsync(ruleSet);

        Confirmed = true;
        CloseRequested?.Invoke();
    }

    [RelayCommand]
    private void Cancel() {
        Confirmed = false;
        CloseRequested?.Invoke();
    }

    // Falls back to a name derived from the rule set's content when the user leaves the
    // Name field blank — a quick, single-purpose rule set (e.g. just Transliterate) doesn't
    // naturally prompt for a name, so defaulting beats showing a blank row in the list.
    private string ResolveEffectiveName() {
        if (!string.IsNullOrWhiteSpace(Name)) return Name;

        var firstRule = FolderPathRules.Rules.Concat(FileNameRules.Rules).FirstOrDefault();
        return firstRule?.Description ?? "Untitled Rule Set";
    }
}
