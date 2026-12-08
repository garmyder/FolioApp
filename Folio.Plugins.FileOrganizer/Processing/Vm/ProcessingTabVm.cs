// Folio.Plugins.FileOrganizer/Processing/Vm/ProcessingTabVm.cs

using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Contracts.Organizing;
using Folio.PluginApi;
using Folio.Plugins.FileOrganizer.Apply;
using Folio.Plugins.FileOrganizer.Picker;
using Folio.Plugins.FileOrganizer.Preview;
using Folio.Plugins.FileOrganizer.Preview.Vm;

namespace Folio.Plugins.FileOrganizer.Processing.Vm;

/// <summary>
/// The Processing tab's content: lets the user pick files/folders, previews the combined
/// effect of every enabled rule set against them, and applies the approved changes.
/// </summary>
/// <param name="pickerLauncher"></param>
/// <param name="previewService"></param>
/// <param name="applyService"></param>
/// <param name="organizer">The host's organizing rules, whose editor the "Edit rules" button opens.</param>
public sealed partial class ProcessingTabVm(
    IPickerLauncher pickerLauncher,
    IRenamingPreviewService previewService,
    IRenamingApplyService applyService,
    IOrganizerApi organizer) : ObservableObject {

    public ObservableCollection<PreviewGroupVm> Groups { get; } = [];
    private IReadOnlyList<PickerNode>? _lastSelectedNodes;

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isApplyEnabled;

    partial void OnIsBusyChanged(bool value) => RecomputeIsApplyEnabled();

    private void RecomputeIsApplyEnabled() {
        IsApplyEnabled = !IsBusy && Groups.Any(g => g.IsApproved && g.IsActionable);
        ApplyCommand.NotifyCanExecuteChanged(); // leave this too - for activation via the keyboard (Enter)
    }

    /// <summary>
    /// Re-runs the preview for the most recently selected objects, picking up any rule set
    /// or collision-strategy changes made since it was last generated. No-op if nothing has
    /// been selected yet.
    /// </summary>
    public async Task RefreshPreviewIfNeededAsync() {
        if (_lastSelectedNodes is { Count: > 0 })
            await GeneratePreviewAsync(_lastSelectedNodes);
    }

    private async Task GeneratePreviewAsync(IReadOnlyList<PickerNode> selectedNodes) {
        IsBusy = true;
        try {
            _lastSelectedNodes = selectedNodes;

            // The host reads the enabled rule sets and the collision strategy itself.
            var preview = await previewService.GeneratePreviewAsync(selectedNodes);

            Groups.Clear();
            for (var i = 0; i < preview.Count; i++) {
                var groupVm = new PreviewGroupVm(preview[i]) { RowNumber = i + 1 };
                groupVm.PropertyChanged += (_, _) => RecomputeIsApplyEnabled();
                Groups.Add(groupVm);
            }
            RecomputeIsApplyEnabled();
        } finally {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SelectObjects(Window owner) {
        var selectedNodes = await pickerLauncher.PickAsync(owner);
        if (selectedNodes is not { Count: > 0 }) return;

        await GeneratePreviewAsync(selectedNodes);
    }

    [RelayCommand(CanExecute = nameof(IsApplyEnabled))]
    private async Task Apply() {
        IsBusy = true;
        try {
            var approvedEntries = Groups
                .Where(g => g.IsApproved)
                .SelectMany(g => g.Entries)
                .Where(e => e.Entry.Status is RenamingPreviewStatus.WillApply or RenamingPreviewStatus.WillOverwrite)
                .Select(e => e.Entry)
                .ToList();

            var outcomes = await applyService.ApplyAsync(approvedEntries);
            var outcomesByEntry = outcomes.ToDictionary(o => o.Entry);

            foreach (var group in Groups)
                group.ApplyOutcomes(outcomesByEntry);
        } finally {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Opens the host's rule editor over this window; if the rules changed, re-runs the preview
    /// so it reflects them.
    /// </summary>
    [RelayCommand]
    private async Task EditRules(Window owner) {
        if (await organizer.ShowRulesEditorAsync(owner))
            await RefreshPreviewIfNeededAsync();
    }
}
