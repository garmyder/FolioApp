// src/UI/ViewModels/Settings/GenreMappingSettingsVm.cs

using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Application.Genres.Commands.RegisterGenreAlias;
using Folio.Application.Genres.Commands.SaveVerifiedGenres;
using Folio.Application.Genres.Queries.GetAllGenres;
using Folio.Application.Genres.Queries.GetGenresMapping;
using Folio.Application.Genres.Queries.GetVerifiableParents;
using Folio.Application.Languages.Queries.GetContentLanguages;
using Folio.Contracts.DTOs;
using Folio.Core.Genres;
using Folio.Core.Settings;
using Folio.PluginApi;
using Folio.UI.Controls;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Folio.UI.ViewModels.Settings;

public sealed partial class GenreMappingSettingsVm
    : ObservableObject, ISettingsSectionVm, IAsyncLoadable, IApplyable {
    private readonly IMediator _mediator;
    private readonly AppSettings _settings;
    private readonly IUserGenreExtensionsStore _genreExtensionsStore;
    private readonly ILogger<GenreMappingSettingsVm> _logger;

    public string DisplayName => "Genre Mapping";

    public ObservableCollection<GenreMappingRowVm> Rows { get; } = [];
    public IReadOnlyList<GenreParentDto> AvailableParents { get; private set; } = [];
    public IReadOnlyList<LanguageDto> AvailableLanguages { get; private set; } = [];
    public IReadOnlyList<GenreDto> AvailableGenres { get; private set; } = [];

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isDirty;

    public bool HasRows => Rows.Count > 0;

    public GenreMappingSettingsVm(
        IMediator mediator,
        AppSettings settings,
        IUserGenreExtensionsStore genreExtensionsStore,
        ILogger<GenreMappingSettingsVm> logger) {
        _mediator = mediator;
        _settings = settings;
        _genreExtensionsStore = genreExtensionsStore;
        _logger = logger;
        Rows.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasRows));
    }

    public async Task LoadAsync(CancellationToken ct = default) {
        if (IsBusy) return;
        IsBusy = true;
        try {
            var genresTask = _mediator.Send(new GetGenreMappingsQuery(), ct);
            var parentsTask = _mediator.Send(new GetVerifiableParentsQuery(_settings.LanguageCode), ct);
            var languagesTask = _mediator.Send(new GetContentLanguagesQuery(), ct);
            var allGenresTask = _mediator.Send(new GetAllGenresQuery(), ct);

            await Task.WhenAll(genresTask, parentsTask, languagesTask, allGenresTask);

            AvailableParents = parentsTask.Result;
            AvailableLanguages = languagesTask.Result;
            AvailableGenres = allGenresTask.Result;

            OnPropertyChanged(nameof(AvailableParents));
            OnPropertyChanged(nameof(AvailableLanguages));
            OnPropertyChanged(nameof(AvailableGenres));

            Rows.Clear();
            foreach (var dto in genresTask.Result) {
                Rows.Add(new GenreMappingRowVm(dto, AvailableParents, AvailableLanguages));
            }

            IsDirty = false;
        }
        finally {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Routes each dirty row by its mode, then reloads. Wrapped in try/catch because
    /// [RelayCommand]-generated async commands swallow exceptions by default — without this,
    /// any failure here (e.g. a database constraint violation) would silently look like Apply
    /// did nothing at all, with no error and no log entry.
    /// </summary>
    [RelayCommand]
    public async Task ApplyAsync(CancellationToken ct = default) {
        try {
            var newGenreItems = Rows
                .Where(r => !r.IsAliasMode && r.IsDirty && r.IsVerified)
                .Select(r => new GenreVerificationItem(r.GenreId, r.SelectedParent!.GenreId, r.GetTranslations()))
                .ToList();

            await _mediator.Send(new SaveVerifiedGenresCommand(newGenreItems), ct);
            await PersistGenreExtensionsAsync(ct);
            await RegisterGenreAliasesAsync(ct);
            await LoadAsync(ct);
        }
        catch (Exception ex) {
            _logger.LogError(ex, "Genre Mapping Apply failed");
            ConfirmationDialog.ShowMessage(
                System.Windows.Application.Current.MainWindow!,
                "Genre Mapping",
                $"Failed to apply genre mapping changes:\n\n{ex.Message}",
                severity: DialogSeverity.Error);
        }
    }

    public void Commit() {
    }

    private async Task PersistGenreExtensionsAsync(CancellationToken ct) {
        foreach (var row in Rows.Where(r => !r.IsAliasMode && r.IsDirty && r.IsVerified)) {
            var entry = new GenreExtensionEntry(row.Code, row.SelectedParent!.Code, row.GetTranslations());
            await _genreExtensionsStore.AddOrUpdateGenreAsync(entry, ct);
        }
    }

    private async Task RegisterGenreAliasesAsync(CancellationToken ct) {
        foreach (var row in Rows.Where(r => r is { IsAliasMode: true, IsDirty: true, IsVerified: true }))
            await _mediator.Send(new RegisterGenreAliasCommand(row.GenreId, row.AliasTarget!.GenreId), ct);
    }
}
