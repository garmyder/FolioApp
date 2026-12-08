// src/Plugins/PluginHostContextFactory.cs

using System.Runtime.Versioning;
using Folio.Formats.Abstractions;
using Folio.PluginApi;
using Folio.PluginHost;
using Folio.UI.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Folio.Plugins;

/// <summary>
/// Builds <see cref="IPluginHostContext"/> instances for a plugin handle. Shared by the
/// startup load sequence and any later re-activation (e.g. after a library switch), so
/// both paths wire up a plugin's host context identically.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class PluginHostContextFactory(
    IServiceScopeFactory scopeFactory,
    ILoggerFactory loggerFactory,
    PluginMenuRegistry menuRegistry,
    BookOpenRegistry bookOpenRegistry,
    IStatusBarService statusBar,
    IPluginManagementApi management,
    IFormatRegistry formatRegistry) {
    public IPluginHostContext Create(PluginHandle handle) {
        var pluginLogger = new PluginLogger(loggerFactory.CreateLogger($"Plugin.{handle.Id}"));
        return new PluginHostContext(
            pluginLogger, scopeFactory, menuRegistry.CreateApiFor(handle.Id), bookOpenRegistry.CreateApiFor(handle.Id),
            handle.SourceFolder, statusBar, management, formatRegistry);
    }
}
