// src/UI/ViewModels/Settings/GenreMappingRowVm.cs

using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.DTOs;

namespace Folio.UI.ViewModels.Settings;

/// <summary>
/// Editable row representing a single genre mapping entry in the dashboard editor.
/// Each row resolves its unrecognized code in one of two mutually exclusive ways:
/// as a brand-new genre (parent + translations) or as an alias of an existing one.
/// </summary>
public sealed partial class GenreMappingRowVm : ObservableObject {
    // Suppresses IsDirty during the constructor's initial property assignments, which are
    // loading existing database state, not user edits.
    private bool _isInitializing = true;

    // ── Identity ─────────────────────────────────────────────────────────────

    public long GenreId { get; }
    public string Code { get; }
    public IReadOnlyList<GenreTranslationSlotVm> TranslationSlots { get; }

    // ── New-genre mode ───────────────────────────────────────────────────────
    [ObservableProperty] private GenreParentDto? _selectedParent;
    [ObservableProperty] private LanguageDto? _selectedLanguage;
    [ObservableProperty] private string _currentTranslationName = string.Empty;

    // ── Alias mode ───────────────────────────────────────────────────────────
    [ObservableProperty] private bool _isAliasMode;
    [ObservableProperty] private GenreDto? _aliasTarget;

    /// <summary>
    /// True once the user has actually interacted with this row in the current session —
    /// as opposed to a row that merely arrives from the database already "complete" (e.g. a
    /// stray Unverified genre that was previously given a parent and full translations but
    /// never promoted). Apply only acts on dirty rows, so untouched rows can never be
    /// silently re-saved or promoted as a side effect of applying a completely different row.
    /// </summary>
    public bool IsDirty { get; private set; }

    public bool IsNewGenreMode => !IsAliasMode;

    public bool IsVerified => IsAliasMode
        ? AliasTarget is not null
        : SelectedParent is not null && TranslationSlots.All(slot => slot.IsFilled);

    public GenreMappingRowVm(
        GenreMappingDto dto,
        IReadOnlyList<GenreParentDto> availableParents,
        IReadOnlyList<LanguageDto> availableLanguages) {
        GenreId = dto.GenreId;
        Code = dto.Code;

        TranslationSlots = availableLanguages
            .Select(lang => new GenreTranslationSlotVm(
                lang,
                dto.Translations.TryGetValue(lang.Code, out var saved) && saved != Code ? saved : string.Empty))
            .ToList();

        foreach (var slot in TranslationSlots)
            slot.PropertyChanged += OnTranslationSlotPropertyChanged;

        if (dto.ParentId.HasValue)
            SelectedParent = availableParents.FirstOrDefault(p => p.GenreId == dto.ParentId.Value);

        SelectedLanguage = availableLanguages.FirstOrDefault();
        CurrentTranslationName = FindSlot(SelectedLanguage)?.Name ?? string.Empty;

        _isInitializing = false;
    }

    // ── Partial callbacks ─────────────────────────────────────────────────────

    partial void OnSelectedParentChanged(GenreParentDto? value) {
        OnPropertyChanged(nameof(IsVerified));
        MarkDirty();
    }

    partial void OnCurrentTranslationNameChanged(string value) {
        if (FindSlot(SelectedLanguage) is { } slot)
            slot.Name = value;
        MarkDirty();
    }

    private void OnTranslationSlotPropertyChanged(object? sender, PropertyChangedEventArgs e) {
        if (e.PropertyName == nameof(GenreTranslationSlotVm.IsFilled))
            OnPropertyChanged(nameof(IsVerified));
    }

    private void MarkDirty() {
        if (_isInitializing) return;
        IsDirty = true;
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void SwitchLanguage(LanguageDto? previousLanguage, LanguageDto? newLanguage) {
        if (FindSlot(previousLanguage) is { } previousSlot)
            previousSlot.Name = CurrentTranslationName;

        SelectedLanguage = newLanguage;
        CurrentTranslationName = FindSlot(newLanguage)?.Name ?? string.Empty;
    }

    public void SetAliasMode(bool value) {
        IsAliasMode = value;
        OnPropertyChanged(nameof(IsNewGenreMode));
        OnPropertyChanged(nameof(IsVerified));
        MarkDirty();
    }

    public void SetAliasTarget(GenreDto target) {
        AliasTarget = target;
        OnPropertyChanged(nameof(IsVerified));
        MarkDirty();
    }

    public void ClearMapping() {
        AliasTarget = null;
        SelectedParent = null;

        foreach (var slot in TranslationSlots)
            slot.Name = string.Empty;

        CurrentTranslationName = string.Empty;

        SetAliasMode(false);
    }

    public IReadOnlyDictionary<string, string> GetTranslations() =>
        TranslationSlots
            .Where(slot => slot.IsFilled)
            .ToDictionary(slot => slot.Language.Code, slot => slot.Name);

    private GenreTranslationSlotVm? FindSlot(LanguageDto? language) =>
        language is null ? null : TranslationSlots.FirstOrDefault(s => s.Language.Code == language.Code);
}
