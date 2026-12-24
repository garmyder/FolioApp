// src/Infrastructure/Services/LibrarySwitchService.cs

using System.IO;
using Folio.Application.Library.Notifications;
using Folio.Core.Genres;
using Folio.Core.Interfaces;
using Folio.Infrastructure.Data;
using Folio.Infrastructure.Data.Seed;
using Folio.PluginHost;
using Folio.Plugins;
using MediatR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Folio.Infrastructure.Services;

/// <summary>
/// Default <see cref="ILibrarySwitchService"/> implementation. See the interface for the
/// full contract; this class additionally isolates per-plugin failures during disable/reset
/// the same way <see cref="PluginManager.ActivateAsync"/> isolates re-activation failures —
/// one broken plugin gets removed and logged, the switch continues for the rest.
/// </summary>
public sealed class LibrarySwitchService(
    ICurrentLibraryContext currentLibrary,
    ILibraryRegistryService libraryRegistry,
    ILibraryWorkGate gate,
    PluginManager pluginManager,
    PluginMenuRegistry menuRegistry,
    BookOpenRegistry bookOpenRegistry,
    PluginHostContextFactory hostContextFactory,
    IServiceScopeFactory scopeFactory,
    IUserGenreExtensionsStore userGenreExtensionsStore,
    ILogger<LibrarySwitchService> logger) : ILibrarySwitchService {
    private static readonly string[] SqliteSidecarSuffixes = ["-wal", "-shm", "-journal"];

    public async Task SwitchToAsync(string dbFilePath, CancellationToken ct = default) {
        if (IsSamePath(currentLibrary.DbFilePath, dbFilePath))
            return;

        // The whole switch is exclusive: it waits for a running import or dropbox pass
        // and blocks new ones. The notification is published after release, since its
        // handlers only reload UI state and must not run under the gate.
        using (await gate.EnterAsync(ct)) {
            // Validate/migrate the target BEFORE touching any plugin or the active context —
            // a failure here (corrupted file, incompatible schema) must leave everything as-is.
            await MigrateAsync(dbFilePath, ct);

            // Switch only after every plugin has stopped issuing new work against the old connection.
            await RestartPluginsAsync(() => {
                currentLibrary.SetLibrary(dbFilePath);
                return Task.CompletedTask;
            }, ct);

            await libraryRegistry.SetCurrentLibraryAsync(dbFilePath, ct);
        }

        await PublishSwitchedNotificationAsync(dbFilePath, ct);
    }

    public async Task RenameCurrentAsync(string newDbFilePath, CancellationToken ct = default) {
        // Exclusive for the same reason as a switch: no import or dropbox pass may use the file.
        using (await gate.EnterAsync(ct)) {
            var oldDbFilePath = currentLibrary.DbFilePath
                ?? throw new InvalidOperationException("There is no active library to rename.");

            await RestartPluginsAsync(async () => {
                // Pooled idle connections keep the file locked on Windows.
                SqliteConnection.ClearAllPools();
                MoveDatabaseFiles(oldDbFilePath, newDbFilePath);

                currentLibrary.SetLibrary(newDbFilePath);
                await libraryRegistry.RenameCurrentAsync(newDbFilePath, ct);
            }, ct);
        }

        await PublishSwitchedNotificationAsync(newDbFilePath, ct);
    }

    public Task DeleteLibraryFileAsync(string dbFilePath, CancellationToken ct = default) {
        if (IsSamePath(currentLibrary.DbFilePath, dbFilePath))
            throw new InvalidOperationException("Cannot delete the currently active library.");

        // Any prior activation of this file (a previous session's switch, or the migration
        // check that ran when it was created/opened) may have left a pooled, idle native
        // connection holding an OS-level file handle — which would make File.Delete fail with
        // "file in use" on Windows even though nothing in the app is actively using it now.
        SqliteConnection.ClearAllPools();

        File.Delete(dbFilePath);
        foreach (var suffix in SqliteSidecarSuffixes) {
            var sidecarPath = dbFilePath + suffix;
            if (File.Exists(sidecarPath))
                File.Delete(sidecarPath);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Disables and resets all loaded plugins, applies <paramref name="changeLibrary"/> and reactivates them.
    /// Plugins are reactivated even if the change fails, so they never stay disabled.
    /// </summary>
    private async Task RestartPluginsAsync(Func<Task> changeLibrary, CancellationToken ct) {
        // Snapshot up front: ResetInstanceAsync mutates PluginManager's internal
        // dictionary, so re-querying LoadedPlugins mid-loop would be unsafe.
        var handles = pluginManager.LoadedPlugins;

        var survivors = new List<PluginHandle>(handles.Count);
        foreach (var handle in handles) {
            var reset = await DisableAndResetAsync(handle, ct);
            if (reset is not null) survivors.Add(reset);
        }

        try {
            await changeLibrary();
        } finally {
            foreach (var handle in survivors)
                await ReactivateAsync(handle, CancellationToken.None);
        }
    }

    /// <summary>Moves a database file together with its SQLite sidecar files.</summary>
    private static void MoveDatabaseFiles(string source, string target) {
        File.Move(source, target);

        foreach (var suffix in SqliteSidecarSuffixes) {
            if (File.Exists(source + suffix))
                File.Move(source + suffix, target + suffix, overwrite: true);
            else if (!IsSamePath(source, target))
                File.Delete(target + suffix); // a stale sidecar must not be applied to the renamed database
        }
    }

    /// <summary>Disables and resets one plugin; on any failure, logs and removes it instead of aborting the switch.</summary>
    private async Task<PluginHandle?> DisableAndResetAsync(PluginHandle handle, CancellationToken ct) {
        try {
            await handle.Instance.DisableAsync(ct);
            RemoveContributions(handle.Id);
            return await pluginManager.ResetInstanceAsync(handle.Id, ct);
        } catch (Exception ex) {
            logger.LogError(ex, "Plugin '{PluginId}' threw while disabling for library switch; removing it", handle.Id);
            RemoveContributions(handle.Id);
            await pluginManager.RemoveAsync(handle.Id);
            return null;
        }
    }

    /// <summary>Drops everything a plugin registered with the host, so a fresh instance can register again without leaving stale entries.</summary>
    private void RemoveContributions(string pluginId) {
        menuRegistry.RemoveForPlugin(pluginId);
        bookOpenRegistry.RemoveForPlugin(pluginId);
    }

    /// <summary>Rebuilds the host context for a freshly reset instance and re-runs Initialize + Enable.</summary>
    private async Task ReactivateAsync(PluginHandle handle, CancellationToken ct) {
        var hostContext = hostContextFactory.Create(handle);
        var activation = await pluginManager.ActivateAsync(handle, hostContext, ct);

        if (!activation.IsSuccess)
            logger.LogError("Plugin '{PluginId}' failed to reactivate after library switch: {Error}",
                activation.PluginId, activation.Error);
    }

    /// <summary>
    /// Applies pending migrations to the target file via a standalone DbContext — deliberately
    /// bypassing ICurrentLibraryContext/DI so this check has no effect on the active library
    /// until it succeeds. Also merges reference and user-confirmed genre data via
    /// <see cref="DbSeeder"/> — additive and idempotent, so this runs on every switch (not just
    /// for brand-new files), keeping an already-existing library in sync with genre extensions
    /// confirmed while working in a different one.
    /// </summary>
    private async Task MigrateAsync(string dbFilePath, CancellationToken ct) {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseSqlite($"Data Source={dbFilePath}")
            .Options;

        await using var db = new LibraryDbContext(options);
        await db.Database.MigrateAsync(ct);
        await DbSeeder.SeedAsync(db, userGenreExtensionsStore);
    }

    private async Task PublishSwitchedNotificationAsync(string dbFilePath, CancellationToken ct) {
        await using var scope = scopeFactory.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await mediator.Publish(new LibrarySwitchedNotification(dbFilePath), ct);
    }

    private static bool IsSamePath(string? a, string? b) =>
        a is not null && b is not null && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
