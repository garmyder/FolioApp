// src/UI/ViewModels/NamingRules/IRuleSetEditorLauncher.cs

using System.Windows;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Opens the rule set editor dialog for a given rule set (or a new one when ruleSetId is null).
/// Abstracts the concrete WPF window away from the list view-model.
/// </summary>
public interface IRuleSetEditorLauncher {
    Task<bool> EditAsync(Window owner, Guid? ruleSetId, CancellationToken ct = default);
}
