// src/UI/ViewModels/AuthorNameVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Folio.UI.ViewModels;

/// <summary>
/// ViewModel for editing an author's structured name (first/last/middle name).
/// </summary>
public sealed partial class AuthorNameVm : ObservableObject {
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private string _firstName;

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private string _lastName;

    [ObservableProperty] private string? _middleName;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    public bool Confirmed { get; private set; }

    public event Action? CloseRequested;

    public AuthorNameVm(string firstName, string lastName, string? middleName) {
        _firstName = firstName;
        _lastName = lastName;
        _middleName = middleName;
    }

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm() {
        var trimmedFirst = FirstName.Trim();
        var trimmedLast = LastName.Trim();

        if (string.IsNullOrWhiteSpace(trimmedFirst) || string.IsNullOrWhiteSpace(trimmedLast)) {
            ErrorMessage = "First name and last name cannot be empty.";
            return;
        }

        FirstName = trimmedFirst;
        LastName = trimmedLast;
        MiddleName = string.IsNullOrWhiteSpace(MiddleName) ? null : MiddleName.Trim();
        Confirmed = true;
        CloseRequested?.Invoke();
    }

    private bool CanConfirm() => !string.IsNullOrWhiteSpace(FirstName) && !string.IsNullOrWhiteSpace(LastName);

    [RelayCommand]
    private void Cancel() {
        Confirmed = false;
        CloseRequested?.Invoke();
    }
}
