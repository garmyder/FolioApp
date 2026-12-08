// src/UI/ViewModels/CreateLibraryVm.cs

using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Core.Settings;

namespace Folio.UI.ViewModels;

/// <summary>
/// ViewModel for the "Create Library" dialog: collects a library name and validates it
/// resolves to a not-yet-existing file under <see cref="LibraryPaths.LibrariesFolder"/>.
/// </summary>
public sealed partial class CreateLibraryVm : ObservableObject {
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private string _libraryName = string.Empty;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    public bool Confirmed { get; private set; }

    /// <summary>Full path of the library file to create. Only meaningful once <see cref="Confirmed"/> is true.</summary>
    public string? ResultPath { get; private set; }

    public event Action? CloseRequested;

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm() {
        var trimmedName = LibraryName.Trim();

        if (string.IsNullOrWhiteSpace(trimmedName)) {
            ErrorMessage = "Library name cannot be empty.";
            return;
        }

        var invalidCharIndex = trimmedName.IndexOfAny(Path.GetInvalidFileNameChars());
        if (invalidCharIndex >= 0) {
            ErrorMessage = $"Library name contains an invalid character: '{trimmedName[invalidCharIndex]}'.";
            return;
        }

        if (LibraryPaths.Exists(trimmedName)) {
            ErrorMessage = $"A library named \"{trimmedName}\" already exists.";
            return;
        }

        LibraryName = trimmedName;
        ResultPath = LibraryPaths.BuildFilePath(trimmedName);
        Confirmed = true;
        CloseRequested?.Invoke();
    }

    private bool CanConfirm() => !string.IsNullOrWhiteSpace(LibraryName);

    [RelayCommand]
    private void Cancel() {
        Confirmed = false;
        CloseRequested?.Invoke();
    }
}
