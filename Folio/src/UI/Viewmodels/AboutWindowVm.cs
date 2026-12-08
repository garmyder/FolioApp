// src/UI/ViewModels/AboutWindowVm.cs

using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text;
using System.Windows;
using CommunityToolkit.Mvvm.Input;
using Folio.Core.Settings;
using Folio.UI.About;
using Serilog;

namespace Folio.UI.ViewModels;

/// <summary>A loaded About section ready for display.</summary>
public sealed record AboutSectionVm(string Title, IReadOnlyList<AboutEntry> Entries);

/// <summary>Collects the rows of every registered <see cref="IAboutSection"/> for the About window.</summary>
public sealed partial class AboutWindowVm(IEnumerable<IAboutSection> sections) {
    public ObservableCollection<AboutSectionVm> Sections { get; } = [];

    /// <summary>Loads all sections in registration order.</summary>
    public async Task LoadAsync(CancellationToken ct = default) {
        foreach (var section in sections)
            Sections.Add(new AboutSectionVm(section.Title, await LoadEntriesAsync(section, ct)));
    }

    /// <summary>Copies every section as plain text, ready to paste into a bug report.</summary>
    [RelayCommand]
    private void CopyDiagnostics() => Clipboard.SetText(BuildDiagnosticsText());

    [RelayCommand]
    private void OpenLogsFolder() =>
        Process.Start(new ProcessStartInfo(LogPaths.Folder) { UseShellExecute = true });

    /// <summary>A failing section must not take the whole window down; it reports its error in place.</summary>
    private static async Task<IReadOnlyList<AboutEntry>> LoadEntriesAsync(IAboutSection section, CancellationToken ct) {
        try {
            return await section.GetEntriesAsync(ct);
        } catch (Exception ex) when (ex is not OperationCanceledException) {
            Log.Warning(ex, "About section '{Title}' failed to load", section.Title);
            return [new("Error", ex.Message)];
        }
    }

    private string BuildDiagnosticsText() {
        var text = new StringBuilder();
        foreach (var section in Sections) {
            text.AppendLine($"[{section.Title}]");
            foreach (var entry in section.Entries)
                text.AppendLine($"{entry.Label}: {entry.Value}");
            text.AppendLine();
        }

        return text.ToString().TrimEnd();
    }
}
