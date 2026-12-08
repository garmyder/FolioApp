// src/UI/ViewModels/GenreTargetNodeVm.cs

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.DTOs;

namespace Folio.UI.ViewModels;

/// <summary>
/// A single node in the alias-target picker's genre tree. Deliberately separate from
/// <see cref="GenreNodeVm"/> (used by the Books tab filter tree) — that node's selectability
/// and live counters are tied to book-filtering semantics that don't apply here: any System
/// or Verified genre is a valid alias target regardless of its own book count.
/// </summary>
public sealed partial class GenreTargetNodeVm : ObservableObject {
    /// <summary>The genre this node represents.</summary>
    public GenreDto Source { get; }

    public string Code => Source.Code;
    public string DisplayName => Source.DisplayName;

    public ObservableCollection<GenreTargetNodeVm> Children { get; } = [];

    [ObservableProperty] private bool _isExpanded;

    /// <summary>Driven by <see cref="ApplyFilter"/>; false hides the node (and its subtree, if nothing inside matches) from the tree.</summary>
    [ObservableProperty] private bool _isVisible = true;

    public GenreTargetNodeVm(GenreDto source) => Source = source;

    /// <summary>
    /// Recursively filters by <paramref name="query"/> against code and display name.
    /// A node stays visible if it matches directly or any descendant matches; matching
    /// branches auto-expand so results are never hidden behind a collapsed parent.
    /// </summary>
    /// <returns>True if this node (or a descendant) should remain visible.</returns>
    public bool ApplyFilter(string query) {
        var anyChildVisible = false;
        foreach (var child in Children) {
            if (child.ApplyFilter(query))
                anyChildVisible = true;
        }

        var selfMatches = string.IsNullOrWhiteSpace(query)
            || DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase)
            || Code.Contains(query, StringComparison.OrdinalIgnoreCase);

        IsVisible = selfMatches || anyChildVisible;

        if (anyChildVisible && !string.IsNullOrWhiteSpace(query))
            IsExpanded = true;

        return IsVisible;
    }
}
