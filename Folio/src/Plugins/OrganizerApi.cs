// src/Plugins/OrganizerApi.cs

using System.Windows;
using Folio.Application.Organizing;
using Folio.Contracts.Organizing;
using Folio.Core.Interfaces;
using Folio.Naming;
using Folio.PluginApi;
using Folio.UI.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Folio.Plugins;

/// <summary>
/// Plugin-facing facade over the host's organizing rules. Each call creates its own DI scope,
/// consistent with the other plugin API facades.
/// </summary>
internal sealed class OrganizerApi(IServiceScopeFactory scopeFactory) : IOrganizerApi {
    // The tokens come from the same NamingPlaceholders the rule engine and the rule editor use,
    // so a plugin can never offer a token the engine does not know.
    public IReadOnlyList<string> PlaceholderTokens {
        get {
            using var scope = scopeFactory.CreateScope();
            return scope.ServiceProvider.GetRequiredService<NamingPlaceholders>().Tokens;
        }
    }

    public async Task<bool> ShowRulesEditorAsync(Window owner) {
        await using var scope = scopeFactory.CreateAsyncScope();
        var editor = scope.ServiceProvider.GetRequiredService<INamingRulesWindowService>();
        return await editor.ShowDialogAsync(owner);
    }

    public async Task<IReadOnlyList<OrganizerPreviewGroup>> PreviewAsync(
        IReadOnlyList<OrganizerPreviewSelection> selections, CancellationToken ct = default) {
        await using var scope = scopeFactory.CreateAsyncScope();
        var preview = scope.ServiceProvider.GetRequiredService<OrganizerPreviewService>();

        try {
            return await preview.PreviewAsync(selections, ct);
        } catch (InvalidOperationException ex) {
            throw new PluginOperationException(ex.Message);
        }
    }

    public async Task<string> ResolveTemplateAsync(string template, long bookId, CancellationToken ct = default) {
        await using var scope = scopeFactory.CreateAsyncScope();
        var services = scope.ServiceProvider;

        var books = await services.GetRequiredService<IUnitOfWork>().Books.GetByIdsForNamingAsync([bookId], ct);
        var book = books.FirstOrDefault()
            ?? throw new PluginOperationException($"The book {bookId} no longer exists in the library.");

        try {
            return services.GetRequiredService<NamingPlaceholders>().Resolve(template, NamingBookFactory.FromBook(book));
        } catch (PlaceholderResolutionException ex) {
            throw new PluginOperationException(ex.Message);
        }
    }
}
