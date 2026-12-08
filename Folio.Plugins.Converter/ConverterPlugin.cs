// Folio.Plugins.Converter/ConverterPlugin.cs

using Folio.Contracts;
using Folio.Naming;
using Folio.PluginApi;
using Folio.Plugins.Converter.Engines;
using Folio.Plugins.Converter.Execution;
using Folio.Plugins.Converter.Extensions;
using Folio.Plugins.Converter.Profiles;
using Folio.Plugins.Converter.Selection;

namespace Folio.Plugins.Converter;

public sealed class ConverterPlugin : IPlugin {
    private IPluginHostContext? _host;
    private ConverterSettings _settings = new();
    private OutputPathResolver _pathResolver = null!;
    private ConverterSelector _selector = null!;

    public string Id => "folio.converter";
    public string Name => "Format Converter";
    public Version Version => new(1, 0, 0);

    public async Task InitializeAsync(IPluginHostContext host, CancellationToken ct = default) {
        _host = host;
        await ReloadConfigurationAsync(ct);

        host.Menu.AddMainMenuItem(new MenuItemDescriptor(
            "Converter Settings",
            async _ => {
                await ConverterSettingsWindow.ShowAsync(host);
                await ReloadConfigurationAsync();
            }));

        var targets = _selector.GetTargetFormats();
        if (targets.Count > 0) {
            host.Menu.AddBookContextMenuItem(new MenuItemDescriptor(
                "Convert",
                Children: targets
                    .Select(t => new MenuItemDescriptor(t.ToString().ToUpperInvariant(), bookIds => OnConvertAsync(t, bookIds)))
                    .ToList()));
        }

        host.Logger.Info($"{Name} initialized ({targets.Count} target format(s) available).");
    }

    // Rebuilds all settings-dependent services; called on startup and after the settings dialog closes.
    private async Task ReloadConfigurationAsync(CancellationToken ct = default) {
        _settings = await _host!.Settings.LoadAsync<ConverterSettings>(ct) ?? new ConverterSettings();
        _settings.ApplyPresets(ConverterPresetLoader.Load(_host.Formats));

        var transliterator = _settings.TransliterateFolderNames ? new CharMapTransliterator() : null;
        _pathResolver = new OutputPathResolver(_settings, _host.Organizer, transliterator);
        _selector = new ConverterSelector(_settings.Profiles.Select(profile => ConverterFactory.Create(profile, _host.Formats)));
    }

    private async Task OnConvertAsync(BookFormat target, long[]? bookIds) {
        if (_host is null || bookIds is not { Length: > 0 }) return;

        var label = target.ToString().ToUpperInvariant();
        var books = await _host.Catalog.GetBooksByIdsAsync(bookIds);
        int succeeded = 0, failed = 0, skipped = 0, processed = 0;

        foreach (var book in books) {
            processed++;
            _host.Progress.ReportProgress($"Converting {processed}/{books.Count}: {book.Title}", processed * 100.0 / books.Count);

            var plans = book.Format == target ? [] : _selector.GetPlans(book.Format, target);
            if (plans.Count == 0) {
                _host.Logger.Info($"Skipped \"{book.Title}\" — no converter route {book.Format} → {label}.");
                skipped++;
                continue;
            }

            // Resolved before the source file is extracted: a bad template fails the book cheaply.
            string destinationPath;
            try {
                destinationPath = await _pathResolver.ResolveAsync(book, target.GetExtension());
            } catch (PluginOperationException ex) {
                _host.Logger.Error($"Failed to convert \"{book.Title}\": {ex.Message}");
                failed++;
                continue;
            }

            await using var resolved = await _host.FileOrganizer.ResolveBookFileAsync(book.BookId);

            if (await TryConvertAsync(plans, book.Title, resolved.Path, destinationPath)) succeeded++;
            else failed++;
        }

        var summary = $"{label} conversion finished: {succeeded} succeeded, {failed} failed, {skipped} skipped.";
        _host.Logger.Info(summary);
        _host.Progress.Complete(summary, failed > 0 ? PluginStatusSeverity.Warning : PluginStatusSeverity.Success);
    }

    // Tries plans best-first; the next plan is used when the previous one fails.
    private async Task<bool> TryConvertAsync(IReadOnlyList<ConversionPlan> plans, string title, string sourcePath, string destinationPath) {
        foreach (var plan in plans) {
            try {
                await ConversionPipeline.RunAsync(plan, sourcePath, destinationPath);
                _host!.Logger.Info($"Converted \"{title}\" via {plan.Description}: {destinationPath}");
                return true;
            } catch (Exception ex) {
                _host!.Logger.Info($"\"{title}\": {plan.Description} failed ({ex.Message}); trying next candidate.");
            }
        }

        _host!.Logger.Error($"Failed to convert \"{title}\": all {plans.Count} candidate plan(s) failed.");
        return false;
    }

    public Task EnableAsync(CancellationToken ct = default) {
        _host?.Logger.Info($"{Name} enabled.");
        return Task.CompletedTask;
    }

    public Task DisableAsync(CancellationToken ct = default) {
        _host?.Logger.Info($"{Name} disabled.");
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() {
        _host?.Logger.Info($"{Name} disposed.");
        return ValueTask.CompletedTask;
    }
}
