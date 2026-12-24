// src/UI/ViewModels/CollectionsTabVm.cs

using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.Application.Collections.Commands.CreateCollection;
using Folio.Application.Collections.Commands.DeleteCollection;
using Folio.Application.Collections.Commands.UpdateCollection;
using Folio.Application.Collections.Queries.GetBooksInCollection;
using Folio.Application.Collections.Queries.GetCollections;
using Folio.Core.Settings;
using Folio.PluginApi;
using Folio.UI.Controls;
using Folio.UI.Services;
using Folio.UI.Views;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.UI.ViewModels;

/// <summary>
/// ViewModel for the Collections tab.
/// Owns the collection list (Create/Rename/Delete) and delegates
/// book list management to <see cref="BooksListVm"/>.
/// </summary>
public sealed partial class CollectionsTabVm : ObservableObject {
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IStatusBarService _statusBar;

    public ObservableCollection<CollectionListItemVm> Collections { get; } = [];

    [ObservableProperty] private CollectionListItemVm? _selectedCollection;

    public BooksListVm Books { get; }

    /// <summary>Width of the left (collections list) column. Bound TwoWay to the ColumnDefinition.</summary>
    [ObservableProperty] private double _splitterWidth;

    // ── Tab-local status (drives placeholder/spinner inside the tab) ──────

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ShowPlaceholder))]
    private bool _isBusy;

    [ObservableProperty] private string _statusText = "Ready";

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ShowPlaceholder))]
    private bool _hasResults;

    public bool ShowPlaceholder => !IsBusy && !HasResults;

    public CollectionsTabVm(IServiceScopeFactory scopeFactory, BooksListVm books,
        AppSettings settings, IStatusBarService statusBar) {
        _scopeFactory = scopeFactory;
        _statusBar = statusBar;
        Books = books;
        _splitterWidth = settings.WindowLayout.CollectionsSplitterWidth;
    }

    // ── Initialization ────────────────────────────────────────────────────

    [RelayCommand]
    public async Task InitializeAsync(CancellationToken ct = default) {
        IsBusy = true;
        StatusText = "Loading collections...";
        _statusBar.ReportProgress(StatusText);
        try {
            await RefreshCollectionsAsync(ct);
            System.Windows.Application.Current.Dispatcher.Invoke(() => Books.Clear());
            HasResults = false;
            StatusText = "Select a collection on the left.";
        }
        finally {
            IsBusy = false;
            _statusBar.CompleteProgress();
            PublishStatus();
        }
    }

    /// <summary>
    /// Pushes this tab's current state to the shared status bar.
    /// Called both after data changes within the tab and whenever the tab becomes active
    /// (see <see cref="MainWindowVm.OnSelectedTabIndexChanged(int)"/>) so switching back to an
    /// already-loaded tab always reflects its real, current state.
    /// </summary>
    public void PublishStatus() {
        if (IsBusy) {
            _statusBar.ReportProgress(StatusText);
            return;
        }

        _statusBar.ShowMessage(HasResults ? Books.BuildSummary() : StatusText);
    }

    // ── Selection ─────────────────────────────────────────────────────────

    /// <summary>Reacts to selection changes from the ListBox TwoWay binding.</summary>
    partial void OnSelectedCollectionChanged(CollectionListItemVm? oldValue, CollectionListItemVm? newValue) {
        if (oldValue is not null) oldValue.IsSelected = false;
        if (newValue is not null) newValue.IsSelected = true;

        // Tells BooksListVm which collection is active so the context menu
        // shows "Remove from This Collection" instead of the add-to list.
        Books.ActiveCollectionId = newValue?.CollectionId;

        _ = LoadBooksForSelectedAsync();
    }

    private async Task LoadBooksForSelectedAsync(CancellationToken ct = default) {
        if (SelectedCollection is null) return;

        IsBusy = true;
        StatusText = "Loading books...";
        _statusBar.ReportProgress(StatusText);
        var hadError = false;
        try {
            var dtos = await SendAsync(new GetBooksInCollectionQuery(SelectedCollection.CollectionId), ct);
            Books.UpdateBooks(dtos);
            HasResults = dtos.Count > 0;
            StatusText = HasResults ? $"{dtos.Count} books in collection." : "This collection is empty.";
        }
        catch (Exception ex) {
            StatusText = $"Error: {ex.Message}";
            HasResults = false;
            hadError = true;
        }
        finally {
            IsBusy = false;
            if (hadError) {
                _statusBar.CompleteProgress(StatusText, StatusSeverity.Error);
            }
            else {
                _statusBar.CompleteProgress();
                PublishStatus();
            }
        }
    }

    // ── Create / Rename / Delete ──────────────────────────────────────────

    [RelayCommand]
    private async Task CreateCollection(CancellationToken ct = default) {
        var result = CollectionNameWindow.ShowDialogFor(System.Windows.Application.Current.MainWindow);
        if (result is null) return;

        try {
            var id = await SendAsync(new CreateCollectionCommand(result.Value.Name, result.Value.Description), ct);
            await RefreshCollectionsAsync(ct);

            var created = Collections.FirstOrDefault(c => c.CollectionId == id);
            if (created is not null) SelectedCollection = created;

            _statusBar.ShowMessage($"Created collection \"{result.Value.Name}\"", StatusSeverity.Success);
        }
        catch (InvalidOperationException ex) {
            Debug.WriteLine($"Create Collection failed: {ex}");
            ConfirmationDialog.ShowMessage(
                System.Windows.Application.Current.MainWindow!,
                "Create Collection failed",
                "Cannot Create Collection",
                severity: DialogSeverity.Error);
        }
    }

    [RelayCommand]
    private async Task RenameCollection(CollectionListItemVm? item, CancellationToken ct = default) {
        var target = item ?? SelectedCollection;
        if (target is null) return;

        var result = CollectionNameWindow.ShowDialogFor(
            System.Windows.Application.Current.MainWindow,
            target.CollectionId, target.Name, target.Description);
        if (result is null) return;

        try {
            await SendAsync(
                new UpdateCollectionCommand(target.CollectionId, result.Value.Name, result.Value.Description), ct);

            target.Name = result.Value.Name;
            target.Description = result.Value.Description;
            _statusBar.ShowMessage($"Renamed to \"{result.Value.Name}\"", StatusSeverity.Success);
        }
        catch (InvalidOperationException ex) {
            Debug.WriteLine($"Rename Collection failed: {ex}");
            ConfirmationDialog.ShowMessage(
                System.Windows.Application.Current.MainWindow!,
                "Rename Collection failed",
                "Cannot Rename Collection",
                severity: DialogSeverity.Error);
        }
    }

    [RelayCommand]
    private async Task DeleteCollection(CollectionListItemVm? item, CancellationToken ct = default) {
        var target = item ?? SelectedCollection;
        if (target is null) return;

        var confirm = ConfirmationDialog.Show(
            System.Windows.Application.Current.MainWindow!,
            "Delete",
            //language=text
            $"Delete collection '{target.Name}'?\n\nBooks will not be deleted, only removed from this collection.",
            confirmText: "Delete",
            severity: DialogSeverity.Warning);

        if (!confirm) return;

        await SendAsync(new DeleteCollectionCommand(target.CollectionId), ct);
        Collections.Remove(target);

        if (SelectedCollection == target) {
            SelectedCollection = null;
            Books.Clear();
            HasResults = false;
            StatusText = "Select a collection on the left.";
        }

        _statusBar.ShowMessage($"Deleted collection \"{target.Name}\"", StatusSeverity.Success);
    }

    // ── Cross-tab synchronization ─────────────────────────────────────────

    /// <summary>
    /// Keeps collection counters accurate when membership changes on any tab.
    /// Also refreshes the visible book list when the affected collection is currently open here
    /// and the change originated from a different grid.
    /// </summary>
    public void HandleCollectionMembershipChanged(BookCollectionsChangedEventArgs args, BooksListVm source) {
        var item = Collections.FirstOrDefault(c => c.CollectionId == args.CollectionId);
        item?.UpdateBookCount(args.Delta);

        if (source != Books && SelectedCollection?.CollectionId == args.CollectionId)
            _ = LoadBooksForSelectedAsync();
    }

    // ── Private helpers ───────────────────────────────────────────────────

    private async Task RefreshCollectionsAsync(CancellationToken ct) {
        var dtos = await SendAsync(new GetCollectionsQuery(), ct);
        var selectedId = SelectedCollection?.CollectionId;

        System.Windows.Application.Current.Dispatcher.Invoke(() => {
            Collections.Clear();
            SelectedCollection = null;

            foreach (var dto in dtos) {
                var item = new CollectionListItemVm(dto.CollectionId, dto.Name, dto.Description, dto.BookCount);
                if (dto.CollectionId == selectedId) {
                    item.IsSelected = true;
                    SelectedCollection = item;
                }

                Collections.Add(item);
            }
        });
    }

    // ── MediatR helpers ──────────────────────────────────────────────────

    private async Task<T> SendAsync<T>(IRequest<T> request, CancellationToken ct = default) {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        return await mediator.Send(request, ct);
    }

    private async Task SendAsync(IRequest request, CancellationToken ct = default) {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Send(request, ct);
    }
}
