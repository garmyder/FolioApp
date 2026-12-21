// App.xaml.cs

using System.IO;
using System.Windows;
using System.Windows.Threading;
using Folio.Application;
using Folio.Application.Dropbox;
using Folio.Application.Organizing;
using Folio.Application.Organizing.Rules;
using Folio.Core.Genres;
using Folio.Core.Interfaces;
using Folio.Core.Settings;
using Folio.Formats.Abstractions;
using Folio.Infrastructure;
using Folio.Infrastructure.Data;
using Folio.Infrastructure.Data.Seed;
using Folio.Infrastructure.Modules;
using Folio.Infrastructure.Services;
using Folio.Infrastructure.Settings;
using Folio.Naming;
using Folio.PluginApi;
using Folio.PluginHost;
using Folio.Plugins;
using Folio.UI.About;
using Folio.UI.Controls;
using Folio.UI.Services;
using Folio.UI.ViewModels;
using Folio.UI.ViewModels.NamingRules;
using Folio.UI.ViewModels.Settings;
using Folio.UI.Views;
using Folio.UI.Views.Genres;
using Folio.UI.Views.NamingRules;
using Folio.UI.Views.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Serilog;

namespace Folio;
public partial class App {
    /// <summary>Registers all application services into the DI container.</summary>
    private static IServiceCollection ConfigureServices(
        ISettingsService settingsService,
        AppSettings appSettings,
        ILibraryRegistryService libraryRegistry,
        ICurrentLibraryContext currentLibraryContext) {
        var services = new ServiceCollection();

        services.AddLogging(b => b.AddSerilog(dispose: true));
        services.AddInfrastructure(currentLibraryContext);
        services.AddApplication();

        // Format modules: the registry is filled at startup (see LoadFormatModules), before plugins are loaded.
        services.AddSingleton<FormatRegistry>();
        services.AddSingleton<IFormatRegistry>(sp => sp.GetRequiredService<FormatRegistry>());
        services.AddSingleton<ModuleLoader>();

        // Settings: already loaded above (resolving the startup library depends on it) —
        // register the existing instances rather than a lazy factory.
        services.AddSingleton(settingsService);
        services.AddSingleton(appSettings);
        services.AddSingleton(libraryRegistry);

        // Status bar: single surface for all tabs.
        services.AddSingleton<IStatusBarService, StatusBarService>();

        // Import placement: flat default until naming rules move into the host.
        services.AddSingleton<IImportPlacementStrategy, RuleSetPlacementStrategy>();

        // Main window
        services.AddTransient<MainWindow>();
        services.AddTransient<MainWindowVm>();

        // Authors tab books list (dedicated instance — not shared with Books/Collections tabs)
        services.AddTransient<BooksListVm>();

        // Books tab
        services.AddTransient<FiltersTabVm>();

        // Import window — factory for a fresh instance per session
        services.AddTransient<ImportWindow>();
        services.AddTransient<ImportWindowVm>();
        services.AddSingleton(CreateScopedWindowFactory<ImportWindow>);
        services.AddSingleton<IImportLogExporter, CsvImportLogExporter>();

        // Auto-import
        // Shared import session (manual import and dropbox import); Scoped to share the caller's DbContext.
        services.AddScoped<ImportSessionFactory>();
        // One dropbox pass; Scoped to share the DbContext with the import session.
        services.AddScoped<IDropboxImporter, DropboxImporter>();
        services.AddSingleton<IDropboxActivityReporter, DropboxStatusReporter>();
        services.AddSingleton<DropboxWatcherService>();
        services.AddSingleton<DropboxIssueLog>();

        // Collections tab
        services.AddTransient<CollectionsTabVm>();

        // Saving columns width and sync service
        services.AddSingleton<ColumnWidthSyncCoordinator>();

        // Settings window — factory for a fresh instance per session
        services.AddTransient<SettingsWindow>();
        services.AddSingleton(CreateScopedWindowFactory<SettingsWindow>);
        services.AddTransient<SettingsWindowVm>();
        // services.AddTransient<GeneralSettingsVm>();
        services.AddTransient<LibraryPathsSettingsVm>();
        services.AddTransient<GenreMappingSettingsVm>();

        // Genre Mapping window — standalone (moved out of Settings so it isn't constrained by
        // the small Settings dialog; will grow a genre tree + search for alias assignment).
        services.AddTransient<GenreMappingWindow>();
        services.AddSingleton(CreateScopedWindowFactory<GenreMappingWindow>);

        // Naming Rules window — the one editor of the renaming rules, opened from the main menu and
        // from the File Organizer window. Rules live in the host, so it works with the plugin disabled.
        services.AddSingleton<IRuleDefinitionVmFactory, RuleDefinitionVmFactory>();
        services.AddSingleton<IRuleSetEditorLauncher, RuleSetEditorLauncher>();
        services.AddTransient<NamingRulesVm>();
        services.AddTransient<NamingRulesWindow>();
        services.AddSingleton(CreateScopedWindowFactory<NamingRulesWindow>);
        services.AddSingleton<INamingRulesWindowService, NamingRulesWindowService>();

        // Multi-library hot-swap
        services.AddSingleton<IUserGenreExtensionsStore, JsonUserGenreExtensionsStore>();
        services.AddSingleton<ILibrarySwitchService, LibrarySwitchService>();

        // Serializes manual import, dropbox import and library switching.
        services.AddSingleton<ILibraryWorkGate, LibraryWorkGate>();

        // Plugins
        services.AddSingleton<PluginMenuRegistry>();
        services.AddSingleton<BookOpenRegistry>();
        services.AddSingleton<PluginDiscovery>();
        services.AddSingleton<PluginAutoLoadStore>();
        services.AddSingleton<PluginManager>();
        services.AddSingleton<PluginHostContextFactory>();
        services.AddSingleton(sp => new Lazy<PluginHostContextFactory>(sp.GetRequiredService<PluginHostContextFactory>));
        services.AddSingleton<PluginLifecycleService>();
        services.AddSingleton<IPluginManagementApi>(sp => sp.GetRequiredService<PluginLifecycleService>());

        // Reader
        services.AddSingleton<OsBookOpener>();

        // New authors tracker
        services.AddSingleton<INewAuthorsTracker, NewAuthorsTracker>();

        // File organizing: rules storage and the rule engine shared by preview and dropbox import.
        services.AddSingleton<IOrganizerRulesStore, JsonOrganizerRulesStore>();
        services.TryAddSingleton<ITransliterator, CharMapTransliterator>();
        services.AddSingleton<NamingPlaceholders>();
        services.AddSingleton<IRenamingRuleFactory, RenamingRuleFactory>();
        services.AddSingleton<RenamingPlannerProvider>();
        services.AddSingleton<LibraryLayout>();
        services.AddSingleton<OrganizerPreviewService>();

        // About
        services.AddTransient<IAboutSection, AppInfoSection>();
        services.AddTransient<IAboutSection, RuntimeInfoSection>();
        services.AddTransient<IAboutSection, LibrarySection>();
        services.AddTransient<IAboutSection, PluginsSection>();
        services.AddTransient<IAboutSection, FormatModulesSection>();
        services.AddTransient<AboutWindowVm>();
        services.AddTransient<AboutWindow>();
        services.AddSingleton(CreateScopedWindowFactory<AboutWindow>);

        return services;
    }

    private readonly IServiceProvider _serviceProvider;

    public App() {
        // The one and only settings file lives next to the executable, in development and in release alike.
        var settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");

        // First run: create the file from the embedded template, so it already holds the Serilog settings.
        DefaultSettingsFile.EnsureExists(settingsPath);

        // Serilog reads only the "Serilog" section via IConfiguration (read-only).
        // AppState section is handled separately by ISettingsService (read-write).
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(settingsPath, optional: true, reloadOnChange: true)
            .Build();

        var logFilePath = LogPaths.FilePath;
        if (File.Exists(logFilePath)) File.Delete(logFilePath);

        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .WriteTo.File(
                path: logFilePath,
                rollingInterval: RollingInterval.Infinite,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        // Settings must be loaded — and the active library resolved — before the DI container
        // is built, since ICurrentLibraryContext's initial value feeds AddInfrastructure.
        var settingsService = new SettingsService(settingsPath);
        var appSettings = settingsService.Load();
        var libraryRegistry = new LibraryRegistryService(appSettings, settingsService);

        var legacyDefaultPath = Path.Combine(AppContext.BaseDirectory, "library.db");
        var libraryPath = libraryRegistry
            .ResolveStartupLibraryAsync(legacyDefaultPath)
            .GetAwaiter().GetResult();

        Log.Information("Folio {Version} starting; base directory '{BaseDirectory}'",
            typeof(App).Assembly.GetName().Version, AppContext.BaseDirectory);
        Log.Information("Startup library: {LibraryPath}", libraryPath ?? "(none)");

        // First run: no library is created automatically. libraryPath stays null until the user
        // creates the first one via the New menu item; an existing legacy library.db is still adopted above.
        var currentLibraryContext = new CurrentLibraryContext(libraryPath);

        // Fail fast on missing registrations while debugging.
        _serviceProvider = ConfigureServices(settingsService, appSettings, libraryRegistry, currentLibraryContext)
            .BuildServiceProvider(new ServiceProviderOptions {
                ValidateOnBuild = System.Diagnostics.Debugger.IsAttached
            });
    }

    /// <summary>
    /// Wraps a window factory so every invocation resolves the window (and its full DI graph,
    /// including Scoped services like LibraryDbContext) from a fresh scope instead of the root
    /// container — otherwise a Scoped dependency resolved once from root is cached there for
    /// the app's lifetime, surviving any later library switch.
    /// </summary>
    private static Func<TWindow> CreateScopedWindowFactory<TWindow>(IServiceProvider sp) where TWindow : Window {
        return () => {
            var scope = sp.CreateAsyncScope();
            var window = scope.ServiceProvider.GetRequiredService<TWindow>();
            window.Closed += async (_, _) => await scope.DisposeAsync();
            return window;
        };
    }

    protected override async void OnStartup(StartupEventArgs e) {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;

        var splash = new SplashWindow();
        splash.Show();

        // Fire-and-forget: errors are handled inside, and startup must not wait for the disk.
        _ = Task.Run(OsBookOpener.CleanupTemp);

        // First run: no library yet, so there is nothing to migrate or seed.
        if (_serviceProvider.GetRequiredService<ICurrentLibraryContext>().HasLibrary) {
            using var scope = _serviceProvider.CreateScope();
            splash.SetStatus("Updating database…");
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var genreExtensionsStore = scope.ServiceProvider.GetRequiredService<IUserGenreExtensionsStore>();

            await Task.Run(() => {
                db.Database.Migrate();
                DbSeeder.SeedAsync(db, genreExtensionsStore).Wait();
            });
        }

        splash.SetStatus("Loading format modules…");
        await Task.Run(() => LoadFormatModules(_serviceProvider));

        splash.SetStatus("Loading plugins…");
        await LoadPluginsAsync();

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        MainWindow = mainWindow; // explicit — prevents the splash from becoming Application.MainWindow
        mainWindow.Show();
        splash.Close();
        _serviceProvider.GetRequiredService<DropboxWatcherService>().Start();
    }

    protected override void OnExit(ExitEventArgs e) {
        // Safe to block: DisposeAsync never resumes on the UI context (ConfigureAwait(false) on every await).
        _serviceProvider.GetRequiredService<DropboxWatcherService>().DisposeAsync().AsTask().GetAwaiter().GetResult();

        // Persist settings synchronously — last guaranteed execution point before process ends.
        var settingsService = _serviceProvider.GetRequiredService<ISettingsService>();
        var settings = _serviceProvider.GetRequiredService<AppSettings>();
        settingsService.SaveAsync(settings).GetAwaiter().GetResult();
        Log.CloseAndFlush();

        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e) {
        HandleException(e.Exception);
        e.Handled = true; // Prevents accidental closing of the application
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e) {
        HandleException(e.Exception);
        e.SetObserved(); // Marks the error as processed
    }

    private void OnCurrentDomainUnhandledException(object sender, UnhandledExceptionEventArgs e) {
        if (e.ExceptionObject is Exception ex) {
            HandleException(ex);
        }
    }

    private void HandleException(Exception ex) {
        // Serilog will write the stack trace and details to the app.log file
        Log.Logger.Error(ex, "Critical uncaught error: {Message}", ex.Message);

        // We display an understandable window for the user instead of a sudden closing
        MessageBox.Show(
            $"An unexpected error occurred:\n\n{ex.Message}\n\nThe details are recorded in the log file.",
            "Application error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    /// <summary>
    /// Discovers and loads all valid, auto-load-enabled plugins from the plugins/ folder next
    /// to the executable. A plugin flagged disabled via PluginAutoLoadStore is skipped entirely —
    /// the user turned it off precisely to keep it from starting.
    /// </summary>
    private async Task LoadPluginsAsync() {
        var logger = _serviceProvider.GetRequiredService<ILogger<App>>();
        var discovery = _serviceProvider.GetRequiredService<PluginDiscovery>();
        var autoLoadStore = _serviceProvider.GetRequiredService<PluginAutoLoadStore>();
        var discovered = discovery.Discover(PluginPaths.RootFolder);

        if (discovered.Count == 0) {
            logger.LogInformation("No plugins found in '{PluginsRoot}'", PluginPaths.RootFolder);
            return;
        }

        var lifecycleService = _serviceProvider.GetRequiredService<PluginLifecycleService>();

        foreach (var plugin in discovered) {
            if (plugin.IsValid && autoLoadStore.IsAutoLoadDisabled(plugin.Manifest!.Id)) {
                logger.LogInformation("Plugin '{PluginId}' is disabled; skipping auto-load", plugin.Manifest.Id);
                continue;
            }

            var result = await lifecycleService.LoadAndActivateAsync(plugin, CancellationToken.None);

            if (!result.IsSuccess)
                logger.LogError("Failed to load plugin '{PluginId}': {Error}", result.PluginId, result.Error);
        }
    }

    private static void LoadFormatModules(IServiceProvider services) {
        var directory = Environment.GetEnvironmentVariable("FOLIO_MODULES_DIR")
                        ?? Path.Combine(AppContext.BaseDirectory, "modules");

        services.GetRequiredService<ModuleLoader>()
            .LoadAll(directory, services.GetRequiredService<IFormatRegistry>());
    }
}
