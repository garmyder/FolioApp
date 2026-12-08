// Folio.Plugins.FileOrganizer/Preview/Vm/PreviewEntryVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.Organizing;
using Folio.Plugins.FileOrganizer.Apply;

namespace Folio.Plugins.FileOrganizer.Preview.Vm;

/// <summary>
/// Bindable wrapper around one book's simulated <see cref="RenamingPreviewEntry"/>, shown as
/// a detail row under its group. Carries the entry's own Apply outcome once a run completes.
/// </summary>
public sealed partial class PreviewEntryVm(RenamingPreviewEntry entry) : ObservableObject {
    public RenamingPreviewEntry Entry { get; } = entry;
    public bool HasError => Entry.Status == RenamingPreviewStatus.Error;

    [ObservableProperty] private ApplyOutcomeStatus? _appliedStatus;
    [ObservableProperty] private string? _appliedErrorMessage;
}
