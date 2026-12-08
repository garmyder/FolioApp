// src/UI/ViewModels/NamingRules/RuleSetListVm.cs

using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Contracts.Organizing;
using Folio.Core.Interfaces;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Lists the user's renaming rule sets and provides add/edit/delete/reorder operations,
/// delegating dialog presentation to <see cref="IRuleSetEditorLauncher"/>.
/// </summary>
/// <param name="store">Storage of the rule sets.</param>
/// <param name="editorLauncher">Opens the rule set editor dialog.</param>
public sealed partial class RuleSetListVm(IOrganizerRulesStore store, IRuleSetEditorLauncher editorLauncher) : ObservableObject {
    public ObservableCollection<RenamingRuleSet> RuleSets { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditRuleSetCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteRuleSetCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveDownCommand))]
    private RenamingRuleSet? _selectedRuleSet;

    public async Task LoadAsync(CancellationToken ct = default) {
        var rules = await store.GetAsync(ct);
        RuleSets.Clear();
        foreach (var ruleSet in rules.RuleSets)
            RuleSets.Add(ruleSet);
    }

    [RelayCommand]
    private async Task AddRuleSet(Window owner) {
        if (await editorLauncher.EditAsync(owner, ruleSetId: null))
            await LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task EditRuleSet(Window owner) {
        if (await editorLauncher.EditAsync(owner, SelectedRuleSet!.Id))
            await LoadAsync();
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private async Task DeleteRuleSet() {
        await store.DeleteRuleSetAsync(SelectedRuleSet!.Id);
        await LoadAsync();
    }

    private bool HasSelection() => SelectedRuleSet is not null;

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private async Task MoveUp() {
        var index = RuleSets.IndexOf(SelectedRuleSet!);
        RuleSets.Move(index, index - 1);
        await PersistOrderAsync();
        NotifyReorderCommands();
    }

    private bool CanMoveUp() => SelectedRuleSet is not null && RuleSets.IndexOf(SelectedRuleSet) > 0;

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private async Task MoveDown() {
        var index = RuleSets.IndexOf(SelectedRuleSet!);
        RuleSets.Move(index, index + 1);
        await PersistOrderAsync();
        NotifyReorderCommands();
    }

    private bool CanMoveDown() => SelectedRuleSet is not null && RuleSets.IndexOf(SelectedRuleSet) < RuleSets.Count - 1;

    private void NotifyReorderCommands() {
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }

    private Task PersistOrderAsync() => store.ReorderAsync([.. RuleSets.Select(rs => rs.Id)]);

    /// <summary>
    /// Toggles a rule set's enabled state, persists it, and refreshes the list so the UI
    /// reflects the saved value rather than an optimistic local guess.
    /// </summary>
    public async Task SetEnabledAsync(RenamingRuleSet ruleSet, bool isEnabled) {
        await store.SaveRuleSetAsync(ruleSet with { IsEnabled = isEnabled });
        await LoadAsync();
    }
}
