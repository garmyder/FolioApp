// Folio.PluginApi/IMenuRegistrationApi.cs

namespace Folio.PluginApi;

public interface IMenuRegistrationApi {
    void AddMainMenuItem(MenuItemDescriptor descriptor);
    void AddBookContextMenuItem(MenuItemDescriptor descriptor);
    void AddAuthorContextMenuItem(MenuItemDescriptor descriptor);
}

/// <summary>
/// Describes a single menu entry contributed by a plugin.
/// A leaf item sets OnClick; a parent item sets Children instead and groups
/// leaf items into a submenu (OnClick is ignored when Children is non-empty).
/// OnClick receives the selected ids relevant to the registration point
/// (book ids for book context menu, a single-element author id array for author context menu).
/// RequiresLibrary marks an entry that works with the active library's books; the host keeps it
/// disabled while no library is active.
/// </summary>
public sealed record MenuItemDescriptor(
    string Header,
    Func<long[]?, Task>? OnClick = null,
    string? IconResourceKey = null,
    IReadOnlyList<MenuItemDescriptor>? Children = null,
    bool RequiresLibrary = false);
