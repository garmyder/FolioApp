// Folio.UI/ViewModels/FilterItemVm.cs

using CommunityToolkit.Mvvm.ComponentModel;

namespace Folio.UI.ViewModels;

public sealed partial class FilterItemVm : ObservableObject {
    /// <summary>Stable code used for filtering logic.</summary>
    public string Code { get; }

    /// <summary>Localized name displayed in the UI.</summary>
    public string DisplayName { get; }

    private readonly Action _onChanged;

    [ObservableProperty] private bool _isSelected;
    partial void OnIsSelectedChanged(bool value) => _onChanged();

    public FilterItemVm(string code, string displayName, Action onChanged) {
        Code = code;
        DisplayName = displayName;
        _onChanged = onChanged;
    }
}
