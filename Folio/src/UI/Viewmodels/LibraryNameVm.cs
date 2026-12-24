// src/UI/ViewModels/LibraryNameVm.cs

using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Core.Settings;

namespace Folio.UI.ViewModels;

/// <summary>
/// ViewModel of the library name dialog, used both to create and to rename a library.
/// A new library goes to <see cref="LibraryPaths.LibrariesFolder"/>; a renamed one stays in its folder.
/// </summary>
public sealed partial class LibraryNameVm : ObservableObject {
    private readonly string? _currentPath;
    private readonly string _originalName;

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private string _libraryName;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    /// <summary>Creates the ViewModel.</summary>
    /// <param name="currentPath">Path of the library being renamed, or null to create a new one.</param>
    public LibraryNameVm(string? currentPath = null) {
        _currentPath = currentPath;
        _originalName = Path.GetFileNameWithoutExtension(currentPath) ?? string.Empty;
        _libraryName = _originalName;
    }

    public string Title => _currentPath is null ? "Create Library" : "Rename Library";
    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    public bool Confirmed { get; private set; }

    /// <summary>Full path of the target library file. Only meaningful once <see cref="Confirmed"/> is true.</summary>
    public string? ResultPath { get; private set; }

    public event Action? CloseRequested;

    /// <summary>Validates the name and closes the dialog with the resulting file path.</summary>
    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm() {
        var name = LibraryName.Trim();

        var invalidCharIndex = name.IndexOfAny(Path.GetInvalidFileNameChars());
        if (invalidCharIndex >= 0) {
            ErrorMessage = $"Library name contains an invalid character: '{name[invalidCharIndex]}'.";
            return;
        }

        var targetPath = LibraryPaths.BuildFilePath(name, Path.GetDirectoryName(_currentPath));

        // A case-only rename points to the same file, so it is not a name conflict.
        var isSameFile = string.Equals(targetPath, _currentPath, StringComparison.OrdinalIgnoreCase);
        if (!isSameFile && File.Exists(targetPath)) {
            ErrorMessage = $"A library named \"{name}\" already exists.";
            return;
        }

        ResultPath = targetPath;
        Confirmed = true;
        CloseRequested?.Invoke();
    }

    /// <summary>The name must be non-empty and differ from the original one.</summary>
    private bool CanConfirm() => LibraryName.Trim() is { Length: > 0 } name && name != _originalName;

    /// <summary>Closes the dialog without a result.</summary>
    [RelayCommand]
    private void Cancel() {
        Confirmed = false;
        CloseRequested?.Invoke();
    }
}
