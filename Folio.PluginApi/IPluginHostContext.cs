// Folio.PluginApi/IPluginHostContext.cs

using System.Windows;

namespace Folio.PluginApi;

/// <summary>
/// Aggregates narrow, purpose-specific host facades exposed to a plugin (ISP).
/// A plugin depends only on the sub-facades it actually needs.
/// Facades are added incrementally as the corresponding host functionality is wired up.
/// </summary>
public interface IPluginHostContext {
    IPluginLogger Logger { get; }
    IBookCatalogApi Catalog { get; }
    IBookMetadataApi Metadata { get; }
    IFileOrganizerApi FileOrganizer { get; }
    /// <summary>The host's file-organizing rules and their preview.</summary>
    IOrganizerApi Organizer { get; }
    IMenuRegistrationApi Menu { get; }
    /// <summary>Registration of handlers that open books (e.g. on a double-click in the books grid).</summary>
    IBookOpenApi BookOpen { get; }
    ISettingsRegistrationApi Settings { get; }
    IProgressReportingApi Progress { get; }

    /// <summary>Capabilities of the format modules (e.g. reading the content of a book).</summary>
    IFormatApi Formats { get; }

    IDialogApi Dialogs { get; }

    /// <summary>
    /// Host-wide plugin lifecycle control (enumerate/load/unload/reload any plugin,
    /// including the caller itself). Same singleton instance across every plugin's
    /// context — unlike Menu/Settings, there is no per-plugin state to scope here.
    /// </summary>
    IPluginManagementApi Management { get; }
    /// <summary>
    /// The application's main window. Plugins should set this as the Owner of any window
    /// they show, so plugin windows consistently center over the application.
    /// </summary>
    Window MainWindow { get; }
}
