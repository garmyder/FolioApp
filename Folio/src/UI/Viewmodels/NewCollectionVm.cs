// src/UI/ViewModels/NewCollectionVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.UI.Views;

namespace Folio.UI.ViewModels;

/// <summary>
/// ViewModel backing <see cref="CollectionNameWindow"/>.
/// Used both for creating a new collection and editing an existing one
/// (when <see cref="CollectionId"/> is set, the window acts in edit mode).
/// </summary>
public sealed partial class NewCollectionVm : ObservableObject {
    /// <summary>Null when creating a new collection; set when editing an existing one.</summary>
    private long? CollectionId { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private string _name = string.Empty;

    [ObservableProperty] private string? _description;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    /// <summary>Set to true by the code-behind when the user confirms with valid input.</summary>
    public bool Confirmed { get; private set; }

    public string Title => CollectionId is null ? "New Collection" : "Edit Collection";

    /// <summary>Raised when the dialog should be closed (after a successful confirm or cancel).</summary>
    public event Action? CloseRequested;

    public NewCollectionVm(long? collectionId = null, string? initialName = null, string? initialDescription = null) {
        CollectionId = collectionId;
        Name = initialName ?? string.Empty;
        Description = initialDescription;
    }

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm() {
        var trimmed = Name.Trim();
        if (string.IsNullOrWhiteSpace(trimmed)) {
            ErrorMessage = "Collection name cannot be empty.";
            return;
        }

        Name = trimmed;
        Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
        Confirmed = true;
        CloseRequested?.Invoke();
    }

    private bool CanConfirm() => !string.IsNullOrWhiteSpace(Name);

    [RelayCommand]
    private void Cancel() {
        Confirmed = false;
        CloseRequested?.Invoke();
    }
}
