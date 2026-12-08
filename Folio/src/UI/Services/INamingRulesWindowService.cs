// src/UI/Services/INamingRulesWindowService.cs

using System.Windows;

namespace Folio.UI.Services;

/// <summary>Opens the Naming Rules window — the one place where the renaming rules are edited.</summary>
public interface INamingRulesWindowService {
    /// <summary>
    /// Shows the window modally over <paramref name="owner"/> and returns when it is closed.
    /// </summary>
    /// <returns>True if the rules or the collision strategy were changed while it was open.</returns>
    Task<bool> ShowDialogAsync(Window owner);
}
