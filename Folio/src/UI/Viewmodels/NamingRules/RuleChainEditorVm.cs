// src/UI/ViewModels/NamingRules/RuleChainEditorVm.cs

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Contracts.Organizing;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Editable, ordered chain of renaming rules with add/remove/reorder operations.
/// Used for both the folder-path and file-name chains of a rule set.
/// </summary>
/// <param name="factory">Creates the editable wrappers for rule definitions.</param>
public sealed partial class RuleChainEditorVm(IRuleDefinitionVmFactory factory) : ObservableObject {
    /// <summary>
    /// Values available for binding an "add rule" type selector.
    /// </summary>
    private static readonly IReadOnlyList<RuleTypeKind> _availableRuleTypes = Enum.GetValues<RuleTypeKind>();
    public IReadOnlyList<RuleTypeKind> AvailableRuleTypes => _availableRuleTypes;

    public ObservableCollection<RuleDefinitionVm> Rules { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveRuleCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveDownCommand))]
    private RuleDefinitionVm? _selectedRule;

    [RelayCommand]
    private void AddRule(RuleTypeKind kind) {
        var rule = factory.CreateNew(kind);
        Rules.Add(rule);
        SelectedRule = rule;
    }

    [RelayCommand(CanExecute = nameof(CanRemoveRule))]
    private void RemoveRule() {
        Rules.Remove(SelectedRule!);
        SelectedRule = null;
    }

    private bool CanRemoveRule() => SelectedRule is not null;

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp() {
        var index = Rules.IndexOf(SelectedRule!);
        Rules.Move(index, index - 1);
        NotifyReorderCommands();
    }

    private bool CanMoveUp() => SelectedRule is not null && Rules.IndexOf(SelectedRule) > 0;

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown() {
        var index = Rules.IndexOf(SelectedRule!);
        Rules.Move(index, index + 1);
        NotifyReorderCommands();
    }

    private bool CanMoveDown() => SelectedRule is not null && Rules.IndexOf(SelectedRule) < Rules.Count - 1;

    private void NotifyReorderCommands() {
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Replaces the current chain with view-models built from the given definitions.
    /// </summary>
    public void LoadFrom(IEnumerable<RuleDefinition> definitions) {
        Rules.Clear();
        foreach (var definition in definitions)
            Rules.Add(factory.FromDefinition(definition));

        SelectedRule = null;
    }

    /// <summary>
    /// Builds the immutable, serializable rule definitions from the current chain.
    /// </summary>
    public IReadOnlyList<RuleDefinition> ToDefinitions() => [.. Rules.Select(r => r.ToDefinition())];
}
