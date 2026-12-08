// Folio.Plugins.FileOrganizer/Preview/Vm/PreviewGroupVm.cs

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.Organizing;
using Folio.Plugins.FileOrganizer.Apply;

namespace Folio.Plugins.FileOrganizer.Preview.Vm;

/// <summary>
/// Bindable wrapper around a simulated <see cref="RenamingPreviewGroup"/> — one row per
/// selected file or folder, expandable to show every affected book's underlying entry.
/// </summary>
public sealed partial class PreviewGroupVm : ObservableObject {
    public RenamingPreviewGroup Group { get; }
    public ObservableCollection<PreviewEntryVm> Entries { get; }
    public string BeforeName => Group.BeforeName;
    public int RowNumber { get; init; }
    public bool HasError => Group.Entries.Any(e => e.Status == RenamingPreviewStatus.Error);
    private const int MaxDetailLines = 20;
    private readonly IReadOnlyList<RenamingPreviewEntry> _errors;

    /// <summary>
    /// The new name; when the rules produced none, the first error message (or the fallback reason),
    /// so the reason is visible right in the row.
    /// </summary>
    public string AfterName => Group.AfterName ?? DescribeMissingAfterName();

    /// <summary>Tooltip text listing which books failed and why; <c>null</c> when nothing failed.</summary>
    public string? ErrorDetails { get; }

    [ObservableProperty] private bool _isApproved;

    /// <summary>
    /// Whether this row has at least one entry Apply can act on.
    /// </summary>
    public bool IsActionable => Group.Entries.Any(e => e.Status is RenamingPreviewStatus.WillApply or RenamingPreviewStatus.WillOverwrite);

    /// <summary>
    /// Aggregate outcome for the group header icon: null before Apply runs, Success only if
    /// every entry that ran succeeded, Failed if any entry failed.
    /// </summary>
    public ApplyOutcomeStatus? AppliedStatus {
        get {
            var statuses = Entries.Select(e => e.AppliedStatus).Where(s => s is not null).Select(s => s!.Value).ToList();
            if (statuses.Count == 0) return null;
            return statuses.Contains(ApplyOutcomeStatus.Failed) ? ApplyOutcomeStatus.Failed : ApplyOutcomeStatus.Success;
        }
    }

    public PreviewGroupVm(RenamingPreviewGroup group) {
        Group = group;
        Entries = new ObservableCollection<PreviewEntryVm>(group.Entries.Select(e => new PreviewEntryVm(e)));
        _errors = [.. group.Entries.Where(e => e.Status == RenamingPreviewStatus.Error)];
        ErrorDetails = BuildErrorDetails(_errors);
        IsApproved = IsActionable;
    }

    /// <summary>
    /// Assigns Apply outcomes to this group's matching entries and refreshes the header status.
    /// </summary>
    public void ApplyOutcomes(IReadOnlyDictionary<RenamingPreviewEntry, RenamingApplyOutcome> outcomesByEntry) {
        foreach (var entryVm in Entries) {
            if (outcomesByEntry.TryGetValue(entryVm.Entry, out var outcome)) {
                entryVm.AppliedStatus = outcome.Status;
                entryVm.AppliedErrorMessage = outcome.ErrorMessage;
            }
        }

        OnPropertyChanged(nameof(AppliedStatus));
    }

    private string DescribeMissingAfterName() {
        if (_errors.Count == 0)
            return $"({Group.AfterNameFallbackReason ?? "unknown"})";

        var first = _errors[0].ErrorMessage ?? "error";
        return _errors.Count == 1 ? first : $"{first} (+{_errors.Count - 1} more)";
    }

    private static string? BuildErrorDetails(IReadOnlyList<RenamingPreviewEntry> errors) {
        if (errors.Count == 0) return null;

        var lines = errors.Take(MaxDetailLines).Select(e =>
            // Some messages already name the book; repeating it would only add noise.
            e.ErrorMessage is { } message && message.Contains(e.Book.Title, StringComparison.Ordinal)
                ? $"• {message}"
                : $"• {e.Book.Title}: {e.ErrorMessage}");

        var hidden = errors.Count - MaxDetailLines;
        return string.Join(Environment.NewLine, hidden > 0 ? lines.Append($"… and {hidden} more") : lines);
    }
}
