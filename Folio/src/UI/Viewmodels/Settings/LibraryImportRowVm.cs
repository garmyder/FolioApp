// src/UI/ViewModels/Settings/LibraryImportRowVm.cs

using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Core.IO;
using Microsoft.Win32;

namespace Folio.UI.ViewModels.Settings;

/// <summary>One row in the library folders list — one library, its import folder and its dropbox folder.</summary>
public sealed partial class LibraryImportRowVm : ObservableObject {
    public required string LibraryFilePath { get; init; }

    // Lowest-friction option: derive the display name from the file name.
    // Swap this for ILibraryRegistryService's own naming if one already exists.
    public string LibraryName => Path.GetFileNameWithoutExtension(LibraryFilePath);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DropboxWarning))]
    private string? _importFolder;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DropboxWarning))]
    private string? _dropboxFolder;

    /// <summary>
    /// Explains why the dropbox folder cannot work with the current paths;
    /// <c>null</c> when it is fine or not set.
    /// </summary>
    public string? DropboxWarning {
        get {
            if (string.IsNullOrWhiteSpace(DropboxFolder)) return null;
            if (string.IsNullOrWhiteSpace(ImportFolder))
                return "Dropbox imports into the library folder — set it first.";

            return FolderPaths.Overlap(DropboxFolder, ImportFolder)
                ? "Dropbox folder must not contain the library folder or lie inside it."
                : null;
        }
    }

    [RelayCommand]
    private void Browse() =>
        ImportFolder = PickFolder($"Select import folder for \"{LibraryName}\"", ImportFolder) ?? ImportFolder;

    [RelayCommand]
    private void Clear() => ImportFolder = null;

    [RelayCommand]
    private void BrowseDropbox() =>
        DropboxFolder = PickFolder($"Select dropbox folder for \"{LibraryName}\"", DropboxFolder) ?? DropboxFolder;

    [RelayCommand]
    private void ClearDropbox() => DropboxFolder = null;

    /// <summary>Shows the folder dialog; returns the chosen folder, or <c>null</c> if cancelled.</summary>
    private static string? PickFolder(string title, string? initialFolder) {
        var dialog = new OpenFolderDialog {
            Title = title,
            InitialDirectory = initialFolder ?? string.Empty
        };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }
}
