// src/Plugins/PluginHostContext.cs

using System.Windows;
using Folio.Formats.Abstractions;
using Folio.PluginApi;
using Folio.UI.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Plugins;

public sealed class PluginHostContext(
    IPluginLogger logger,
    IServiceScopeFactory scopeFactory,
    IMenuRegistrationApi menu,
    IBookOpenApi bookOpen,
    string pluginDirectory,
    IStatusBarService statusBar,
    IPluginManagementApi management,
    IFormatRegistry formatRegistry) : IPluginHostContext {
    public IPluginLogger Logger { get; } = logger;
    public IBookCatalogApi Catalog { get; } = new BookCatalogApi(scopeFactory);
    public IBookMetadataApi Metadata { get; } = new BookMetadataApi(scopeFactory);
    public IFileOrganizerApi FileOrganizer { get; } = new FileOrganizerApi(scopeFactory);
    public IOrganizerApi Organizer { get; } = new OrganizerApi(scopeFactory);
    public IMenuRegistrationApi Menu { get; } = menu;
    public IBookOpenApi BookOpen { get; } = bookOpen;
    public ISettingsRegistrationApi Settings { get; } = new PluginSettingsApi(pluginDirectory);
    public IProgressReportingApi Progress { get; } = new StatusBarProgressApi(statusBar);
    public IDialogApi Dialogs { get; } = new DialogApi();
    public IFormatApi Formats { get; } = new FormatModulesApi(scopeFactory, formatRegistry);
    public IPluginManagementApi Management { get; } = management;

    // Computed at access time, not captured at construction — PluginHostContext is built
    // during LoadPluginsAsync(), before MainWindow exists at all. By the time a plugin
    // actually reads this (never before the user can click its menu item), the app has
    // already called Show() and Application.MainWindow is guaranteed set.
    public Window MainWindow => System.Windows.Application.Current.MainWindow ?? throw new InvalidOperationException();
}
