// src/UI/ViewModels/Settings/GenreTranslationSlotVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.DTOs;

namespace Folio.UI.ViewModels.Settings;

/// <summary>
/// A single language's editable translation slot within a <see cref="GenreMappingRowVm"/> row.
/// Each slot is independently observable, so the mapping row's language ComboBox can show a
/// per-language "filled" indicator, and switching the selected language never risks losing
/// an in-progress edit — there is no shared buffer to flush.
/// </summary>
public sealed partial class GenreTranslationSlotVm : ObservableObject {
    /// <summary>Gets the language this slot's translation applies to.</summary>
    public LanguageDto Language { get; }

    [ObservableProperty] private string _name;

    /// <summary>Gets a value indicating whether this language already has a non-empty translation.</summary>
    public bool IsFilled => !string.IsNullOrWhiteSpace(Name);

    /// <summary>
    /// Initializes a new instance of the <see cref="GenreTranslationSlotVm"/> class.
    /// </summary>
    /// <param name="language">The language this slot represents.</param>
    /// <param name="name">The initial translated name, or empty if not yet provided.</param>
    public GenreTranslationSlotVm(LanguageDto language, string name) {
        Language = language;
        _name = name;
    }

    /// <summary>Invoked automatically by CommunityToolkit when the Name changes.</summary>
    partial void OnNameChanged(string value) => OnPropertyChanged(nameof(IsFilled));
}
