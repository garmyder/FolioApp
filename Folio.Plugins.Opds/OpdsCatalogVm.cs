// Folio.Plugins.Opds/OpdsCatalogVm.cs

using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Folio.PluginApi;
using Folio.Plugins.Opds.Client;
using Folio.Plugins.Opds.Download;
using Folio.Plugins.Opds.Feed;
using Folio.Plugins.Opds.Library;

namespace Folio.Plugins.Opds;

/// <summary>
/// State of the Catalog tab: the catalog chosen in the list and the one connected to, the page being browsed
/// with its history, search, "load more" paging and the cover of the selected entry.
/// </summary>
public sealed partial class OpdsCatalogVm(
    ISettingsRegistrationApi settingsApi, BookDownloadService downloads, BookLookup findExistingBooks)
    : ObservableObject {
    private const int MaxCachedCovers = 50;

    /// <summary>A page the user has seen, kept whole so Back restores it without a new request.</summary>
    private sealed class PageState(string title, List<OpdsEntryVm> entries, Uri? nextUrl) {
        public string Title { get; } = title;
        public List<OpdsEntryVm> Entries { get; } = entries;
        public Uri? NextUrl { get; set; } = nextUrl;
    }

    private readonly Stack<PageState> _history = new();
    private readonly Dictionary<Uri, ImageSource> _covers = [];

    private PageState? _current;
    private OpdsClient? _client;
    private OpdsFeed? _searchFeed; // the latest page that offers a search address
    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _coverCts;
    private readonly CancellationTokenSource _lookupCts = new();
    private string? _lastServerId; // the catalog stored in the settings as the one connected to last
    private OpdsServer? _connected; // the catalog the page on screen belongs to; null until Connect is pressed
    private bool _reloadingServers; // true while the list is refilled: selection changes then are not the user's

    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(ConnectCommand))]
    private OpdsServer? _selectedServer;

    /// <summary>True once Connect was pressed, until another catalog is chosen in the list.</summary>
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(GoHomeCommand)), NotifyCanExecuteChangedFor(nameof(SearchCommand))]
    private bool _isConnected;

    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(OpenSelectedCommand)), NotifyCanExecuteChangedFor(nameof(DownloadSelectedCommand))]
    private OpdsEntryVm? _selectedEntry;

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _pageTitle = string.Empty;
    [ObservableProperty] private string _statusText = string.Empty;
    [ObservableProperty] private bool _isError;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private ImageSource? _cover;

    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(LoadMoreCommand))]
    private bool _hasMore;

    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(GoBackCommand))]
    private bool _canGoBack;

    /// <summary>Enabled catalogs with a valid address.</summary>
    public ObservableCollection<OpdsServer> Servers { get; } = [];

    public ObservableCollection<OpdsEntryVm> Entries { get; } = [];

    /// <summary>
    /// Loads the catalogs from the settings and selects one in the list: the one connected now (after the settings
    /// were saved), otherwise the one connected to last, otherwise the first. Nothing is opened until Connect is pressed.
    /// </summary>
    public async Task InitializeAsync() {
        var settings = await OpdsSettings.LoadAsync(settingsApi);
        var previousId = SelectedServer?.Id; // clearing the list below resets the selection
        _lastServerId = settings.LastServerId;

        var servers = settings.Servers.Where(s => s.Enabled && OpdsServer.IsValidUrl(s.Url)).ToList();

        // Saving the settings keeps the connection and the page on screen when this catalog's definition is unchanged.
        if (_connected is { } connected) {
            var index = servers.FindIndex(s => s.Id == connected.Id);
            if (index >= 0 && IsSameConnection(servers[index], connected)) {
                connected.Name = servers[index].Name;
                servers[index] = connected;
            } else {
                Disconnect();
            }
        }

        _reloadingServers = true;
        try {
            Servers.Clear();
            foreach (var server in servers)
                Servers.Add(server);

            SelectedServer = _connected
                ?? servers.FirstOrDefault(s => s.Id == previousId)
                ?? servers.FirstOrDefault(s => s.Id == settings.LastServerId)
                ?? servers.FirstOrDefault();
        } finally {
            _reloadingServers = false;
        }

        if (_connected is null)
            ReportIdle();
    }

    /// <summary>Stops everything in flight; called when the window closes.</summary>
    public void Shutdown() {
        _loadCts?.Cancel();
        _coverCts?.Cancel();
        _lookupCts.Cancel();
    }

    // Choosing another catalog in the list disconnects: the page on screen no longer matches the choice.
    // Nothing is opened until Connect is pressed.
    partial void OnSelectedServerChanged(OpdsServer? value) {
        if (_reloadingServers || ReferenceEquals(value, _connected))
            return;

        Disconnect();
        ReportIdle();
    }

    partial void OnSelectedEntryChanged(OpdsEntryVm? value) => _ = LoadCover(value);

    // Opens the start page of the catalog chosen in the list. Pressing it again reloads that page.
    [RelayCommand(CanExecute = nameof(CanConnect), AllowConcurrentExecutions = true)]
    private Task Connect() {
        var server = SelectedServer;
        if (server is null)
            return Task.CompletedTask;

        OpdsClient client;
        try {
            client = new OpdsClient(server);
        } catch (OpdsException ex) {
            Report(ex.Message, isError: true);
            return Task.CompletedTask;
        }

        _client = client;
        _connected = server;
        IsConnected = true;

        if (server.Id != _lastServerId) {
            _lastServerId = server.Id;
            _ = RememberServer(server.Id);
        }

        return GoHome();
    }

    private bool CanConnect() => SelectedServer is not null;

    [RelayCommand(CanExecute = nameof(IsConnected), AllowConcurrentExecutions = true)]
    private Task GoHome() => _client is null ? Task.CompletedTask : Navigate(_client.RootUri, resetHistory: true);

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void GoBack() {
        _loadCts?.Cancel();
        Show(_history.Pop());
    }

    [RelayCommand(CanExecute = nameof(IsConnected), AllowConcurrentExecutions = true)]
    private Task Search() {
        var text = SearchText.Trim();
        if (_client is null || text.Length == 0)
            return Task.CompletedTask;

        var uri = _searchFeed?.BuildSearchUri(text);
        if (uri is null) {
            Report("This catalog does not offer search.", isError: true);
            return Task.CompletedTask;
        }

        return Navigate(uri);
    }

    [RelayCommand(CanExecute = nameof(CanOpenSelected), AllowConcurrentExecutions = true)]
    private Task OpenSelected() =>
        SelectedEntry?.Entry.NavigationUrl is { } url ? Navigate(url) : Task.CompletedTask;

    private bool CanOpenSelected() => SelectedEntry?.Entry.NavigationUrl is not null;

    [RelayCommand(CanExecute = nameof(CanDownloadSelected), AllowConcurrentExecutions = true)]
    private Task DownloadSelected() => Download(SelectedEntry);

    private bool CanDownloadSelected() => SelectedEntry?.Kind == OpdsEntryKind.Book;

    [RelayCommand]
    private void CancelDownload() => SelectedEntry?.CancelDownload();

    // Enter and double-click: open a folder, download a book.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ActivateSelected() => SelectedEntry?.Kind switch {
        OpdsEntryKind.Navigation => OpenSelected(),
        OpdsEntryKind.Book => Download(SelectedEntry),
        _ => Task.CompletedTask
    };

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenLink(OpdsLink? link) => link is null ? Task.CompletedTask : Navigate(link.Href);

    [RelayCommand(CanExecute = nameof(HasMore), AllowConcurrentExecutions = true)]
    private Task LoadMore() {
        var client = _client;
        var page = _current;
        var next = page?.NextUrl;
        if (client is null || page is null || next is null)
            return Task.CompletedTask;

        return RunAsync(async ct => {
            var feed = await client.GetFeedAsync(next, ct);
            ct.ThrowIfCancellationRequested();

            var items = feed.Entries.Select(e => new OpdsEntryVm(e)).ToList();
            page.Entries.AddRange(items);
            page.NextUrl = feed.NextUrl;

            foreach (var item in items)
                Entries.Add(item);

            _ = MarkInLibrary(items);

            HasMore = feed.NextUrl is not null;
            ShowCount();
        });
    }

    // Queues the book in the chosen format. The service owns the transfer, so it goes on if the window is closed.
    private async Task Download(OpdsEntryVm? item) {
        var client = _client;
        var choice = item?.SelectedDownload;
        if (client is null || item is null || choice is null || item.IsDownloadActive)
            return;

        var token = item.SetQueued();
        try {
            var savedPath = await downloads.DownloadAsync(client, item.Entry, choice, new Progress<double?>(item.SetProgress), token);
            item.SetDone(savedPath);
            Report($"Downloaded: {item.Title}", isError: false);
        } catch (OperationCanceledException) {
            item.SetCancelled();
        } catch (OpdsException ex) {
            item.SetFailed(ex.Message);
            Report(ex.Message, isError: true);
        }
    }

    // Stores the chosen catalog so the window opens on it next time. A failure here is not worth an error message.
    private async Task RememberServer(string id) {
        try {
            await OpdsSettings.UpdateAsync(settingsApi, settings => settings.LastServerId = id);
        } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            // The next start simply opens the first catalog.
        }
    }

    // Loads a page and makes it current. The page being left goes to the history only after the load succeeded,
    // so a failed request leaves the user where they were.
    private Task Navigate(Uri url, bool resetHistory = false) {
        var client = _client;
        if (client is null)
            return Task.CompletedTask;

        return RunAsync(async ct => {
            var feed = await client.GetFeedAsync(url, ct);
            ct.ThrowIfCancellationRequested();

            if (feed.SearchTemplate is not null)
                _searchFeed = feed;

            if (resetHistory)
                _history.Clear();
            else if (_current is not null)
                _history.Push(_current);

            Show(new PageState(feed.Title, feed.Entries.Select(e => new OpdsEntryVm(e)).ToList(), feed.NextUrl));
        });
    }

    private void Show(PageState page) {
        _current = page;

        Entries.Clear();
        foreach (var entry in page.Entries)
            Entries.Add(entry);

        PageTitle = page.Title;
        HasMore = page.NextUrl is not null;
        CanGoBack = _history.Count > 0;
        ShowCount();

        // Also after Back: the library may have changed since the page was first shown.
        _ = MarkInLibrary(page.Entries);
    }

    // Runs one load at a time: a new request cancels the previous one, whose outcome is then ignored.
    private async Task RunAsync(Func<CancellationToken, Task> load) {
        _loadCts?.Cancel();
        var cts = _loadCts = new CancellationTokenSource();

        IsBusy = true;
        Report("Loading…", isError: false);

        try {
            await load(cts.Token);
        } catch (OperationCanceledException) {
            // Superseded by a newer request, or the window was closed: nothing to report.
        } catch (OpdsException ex) {
            Report(ex.Message, isError: true);
        } finally {
            if (_loadCts == cts)
                IsBusy = false;
        }
    }

    private async Task LoadCover(OpdsEntryVm? item) {
        _coverCts?.Cancel();
        Cover = null;

        var client = _client;
        if (client is null || item?.Entry.CoverUrl is not { } url)
            return;

        if (_covers.TryGetValue(url, out var cached)) {
            Cover = cached;
            return;
        }

        var cts = _coverCts = new CancellationTokenSource();
        try {
            var bytes = await client.GetBytesAsync(url, cts.Token);
            var image = await Task.Run(() => ImageDecoder.Decode(bytes), cts.Token);
            if (image is null || cts.IsCancellationRequested)
                return;

            if (_covers.Count >= MaxCachedCovers)
                _covers.Clear();

            _covers[url] = image;
            Cover = image;
        } catch (OperationCanceledException) {
            // Another entry was selected meanwhile.
        } catch (OpdsException) {
            // A missing cover is not worth an error message.
        }
    }

    // One request for the page; the marks appear a moment after the page itself, so browsing is never held up.
    private async Task MarkInLibrary(IReadOnlyList<OpdsEntryVm> items) {
        var books = items.Where(item => item.Kind == OpdsEntryKind.Book).ToList();
        if (books.Count == 0)
            return;

        var found = await LibraryLookup.FindAsync(findExistingBooks, [.. books.Select(item => item.Entry)], _lookupCts.Token);

        for (var i = 0; i < books.Count; i++)
            books[i].InLibrary = found[i];
    }

    private void ShowCount() => Report(
        Entries.Count == 0 ? "Nothing found." : $"{Entries.Count}{(HasMore ? "+" : "")} items",
        isError: false);

    private void Report(string message, bool isError) {
        StatusText = message;
        IsError = isError;
    }

    // Drops the connection and everything that belongs to it: pages, history, search, covers.
    private void Disconnect() {
        _loadCts?.Cancel();
        _history.Clear();
        _current = null;
        _searchFeed = null;
        _covers.Clear();
        _client = null;
        _connected = null;
        IsConnected = false;

        Entries.Clear();
        PageTitle = string.Empty;
        HasMore = false;
        CanGoBack = false;
    }

    private void ReportIdle() => Report(
        Servers.Count == 0
            ? "No catalog is set up: add one on the Settings tab."
            : "Press Connect to open the selected catalog.",
        isError: false);

    // Compares what a connection depends on. Passwords are compared decrypted: the protected text differs on every save.
    private static bool IsSameConnection(OpdsServer a, OpdsServer b) =>
        a.Url == b.Url
        && a.Username == b.Username
        && CredentialProtector.Unprotect(a.ProtectedPassword) == CredentialProtector.Unprotect(b.ProtectedPassword);
}
