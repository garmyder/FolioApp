// Folio.Plugins.Reader/ReaderPlugin.cs

using System.Windows;
using Folio.Formats.Abstractions.Content;
using Folio.PluginApi;

namespace Folio.Plugins.Reader;

public sealed class ReaderPlugin : IPlugin {
    private IPluginHostContext? _host;
    private ReaderSettings _settings = new();
    private ReaderWindow? _window;

    public string Id => "folio.reader";
    public string Name => "Book Reader";
    public Version Version => new(1, 0, 0);

    public async Task InitializeAsync(IPluginHostContext host, CancellationToken ct = default) {
        _host = host;
        _settings = await host.Settings.LoadAsync<ReaderSettings>(ct) ?? new ReaderSettings();

        host.Menu.AddBookContextMenuItem(new MenuItemDescriptor("Read", OnReadAsync));
        host.BookOpen.RegisterHandler(new ReaderOpenHandler(host.Formats, OpenBookAsync));

        host.Logger.Info($"{Name} initialized.");
    }

    private async Task OnReadAsync(long[]? bookIds) {
        if (bookIds is { Length: > 0 })
            await OpenBookAsync(bookIds[0]);
    }

    private async Task OpenBookAsync(long bookId) {
        if (_host is null) return;

        var books = await _host.Catalog.GetBooksByIdsAsync([bookId]);
        var book = books.FirstOrDefault();
        if (book is null) return;

        if (!_host.Formats.CanReadContent(book.Format)) {
            _host.Progress.Complete($"Reader: {book.Format} books are not supported yet.", PluginStatusSeverity.Warning);
            return;
        }

        _host.Progress.ReportProgress($"Opening \"{book.Title}\"...", 0);
        try {
            var content = await _host.Formats.ReadContentAsync(book.BookId);
            ShowInWindow(content);

            _host.Progress.Complete($"Opened \"{content.Title}\".", PluginStatusSeverity.Success);
        } catch (Exception ex) {
            _host.Logger.Error($"Failed to open \"{book.Title}\": {ex.Message}");
            _host.Progress.Complete($"Failed to open \"{book.Title}\": {ex.Message}", PluginStatusSeverity.Warning);
        }
    }

    // A single reader window is reused: opening another book replaces the current one.
    private void ShowInWindow(BookContent content) {
        if (_window is null) {
            _window = new ReaderWindow(_settings) { Owner = _host!.MainWindow };
            _window.SettingsChanged += OnSettingsChanged;
            _window.Closed += (_, _) => _window = null;
        }

        _window.OpenBook(content);

        if (_window.WindowState == WindowState.Minimized)
            _window.WindowState = WindowState.Normal;

        _window.Show();
        _window.Activate();
    }

    private void OnSettingsChanged(ReaderSettings settings) {
        _settings = settings;
        _ = SaveSettingsAsync(settings);
    }

    private async Task SaveSettingsAsync(ReaderSettings settings) {
        try {
            await _host!.Settings.SaveAsync(settings);
        } catch (Exception ex) {
            _host!.Logger.Error($"Failed to save reader settings: {ex.Message}");
        }
    }

    private void CloseWindow() => _window?.Dispatcher.Invoke(() => _window?.Close());

    public Task EnableAsync(CancellationToken ct = default) {
        _host?.Logger.Info($"{Name} enabled.");
        return Task.CompletedTask;
    }

    public Task DisableAsync(CancellationToken ct = default) {
        CloseWindow();
        _host?.Logger.Info($"{Name} disabled.");
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() {
        CloseWindow();
        _host?.Logger.Info($"{Name} disposed.");
        return ValueTask.CompletedTask;
    }
}
