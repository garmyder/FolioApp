// src/UI/Services/NamingRulesWindowService.cs

using System.Windows;
using Folio.Core.Interfaces;
using Folio.UI.Views.NamingRules;

namespace Folio.UI.Services;

/// <inheritdoc cref="INamingRulesWindowService"/>
internal sealed class NamingRulesWindowService(
    Func<NamingRulesWindow> windowFactory,
    IOrganizerRulesStore store) : INamingRulesWindowService {
    /// <inheritdoc />
    public async Task<bool> ShowDialogAsync(Window owner) {
        // Every write replaces the stored OrganizerRules instance, so reference equality
        // tells whether the user changed anything while the window was open.
        var before = await store.GetAsync();

        var window = windowFactory();
        window.Owner = owner;
        window.ShowDialog();

        return !ReferenceEquals(before, await store.GetAsync());
    }
}
