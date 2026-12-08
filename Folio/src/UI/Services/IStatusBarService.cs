// src/UI/Services/IStatusBarService.cs

using System.ComponentModel;

namespace Folio.UI.Services;

/// <summary>
/// Centralizes status-bar state so every tab reports through one surface
/// instead of duplicating message-formatting logic per ViewModel.
/// <para>
/// Three independent concerns are exposed on purpose:
/// <see cref="Message"/> is tab-specific context (refreshed on every tab
/// activation via each tab's own PublishStatus method); <see cref="LibraryCountText"/>
/// is a global, stable count-and-name summary that changes only on import, deletion,
/// or a library switch — never on filtering/selection/navigation.
/// </para>
/// </summary>
public interface IStatusBarService : INotifyPropertyChanged {
    /// <summary>Contextual message for the currently active tab, shown on the left.</summary>
    string Message { get; }

    /// <summary>Drives text color in XAML via <c>SeverityToBrushConverter</c>.</summary>
    StatusSeverity Severity { get; }

    /// <summary>Active library name and total book count, shown on the right. Stable across navigation/filtering.</summary>
    string LibraryCountText { get; }

    /// <summary><c>true</c> while a long-running operation is in progress.</summary>
    bool IsBusy { get; }

    /// <summary>0–100 progress of the current operation; meaningless when <see cref="IsBusy"/> is <c>false</c>.</summary>
    double ProgressPercent { get; }

    /// <summary> Library name, or <c>null</c> to omit it from <see cref="LibraryCountText"/>.</summary>
    string? LibraryName { get; }

    /// <summary>Displays a contextual message: current tab state, or a one-off action result.</summary>
    void ShowMessage(string message, StatusSeverity severity = StatusSeverity.Info);

    /// <summary>
    /// Starts a busy state for a long-running operation.
    /// Omit <paramref name="percent"/> for an indeterminate progress bar.
    /// </summary>
    void ReportProgress(string operationLabel, double? percent = null);

    /// <summary>
    /// Ends the busy state. Prefer leaving <paramref name="finalMessage"/> null and calling
    /// the caller's own status-rebuild method right after — passing a message here directly
    /// is only for one-off outcomes (e.g. errors) that don't need a follow-up state rebuild.
    /// </summary>
    void CompleteProgress(string? finalMessage = null, StatusSeverity severity = StatusSeverity.Success);

    /// <summary>Sets the absolute total book count. Call after loading authors (startup, post-import).</summary>
    void SetLibraryBookCount(int total);

    /// <summary>Adjusts the total book count by a delta. Call after book deletion.</summary>
    void AdjustLibraryBookCount(int delta);

    /// <summary>
    /// Sets the active library's display name. Pass <c>null</c> to omit it from
    /// <see cref="LibraryCountText"/> (falls back to a plain count). Call once per
    /// library switch — the name doesn't change between switches, unlike the count.
    /// </summary>
    void SetCurrentLibraryName(string? name);

    /// <summary>
    /// Resets transient state (message, progress) to idle defaults.
    /// Does not touch <see cref="LibraryCountText"/> — intended for explicit full-library
    /// invalidation (e.g. re-import), not routine tab switches.
    /// </summary>
    void Reset();

    /// <summary>True while progress has no known percentage (spinner-style bar); false when ProgressPercent should drive the bar's fill.</summary>
    bool IsProgressIndeterminate { get; }
}
