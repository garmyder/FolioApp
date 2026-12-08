// src/UI/Services/RuleSetEditorLauncher.cs

using System.Windows;
using Folio.Core.Interfaces;
using Folio.UI.ViewModels.NamingRules;
using Folio.UI.Views.NamingRules;

namespace Folio.UI.Services;

/// <summary>
/// Default <see cref="IRuleSetEditorLauncher"/> implementation, backed by the WPF rule set editor window.
/// </summary>
internal sealed class RuleSetEditorLauncher(
    IOrganizerRulesStore store,
    IRuleDefinitionVmFactory vmFactory) : IRuleSetEditorLauncher {
    public async Task<bool> EditAsync(Window owner, Guid? ruleSetId, CancellationToken ct = default) {
        var vm = new RuleSetEditorVm(store, vmFactory);
        await vm.LoadAsync(ruleSetId, ct);

        var window = new RuleSetEditorWindow(vm) { Owner = owner };
        return window.ShowDialog() == true;
    }
}
