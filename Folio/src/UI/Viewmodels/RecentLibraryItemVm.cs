// src/UI/ViewModels/RecentLibraryItemVm.cs

namespace Folio.UI.ViewModels;

/// <summary>Display wrapper for one entry in the "Open Library" recent-files submenu.</summary>
public sealed record RecentLibraryItemVm(string Path) {
    public string DisplayName => System.IO.Path.GetFileNameWithoutExtension(Path);
}
