// src/UI/ViewModels/GenreTargetTreeBuilder.cs

using Folio.Contracts.DTOs;

namespace Folio.UI.ViewModels;

/// <summary>Builds a <see cref="GenreTargetNodeVm"/> hierarchy from a flat, parent-referencing genre list.</summary>
internal static class GenreTargetTreeBuilder {
    public static List<GenreTargetNodeVm> Build(IReadOnlyList<GenreDto> genres) {
        var byId = genres.ToDictionary(g => g.GenreId, g => new GenreTargetNodeVm(g));
        var roots = new List<GenreTargetNodeVm>();

        foreach (var dto in genres) {
            var node = byId[dto.GenreId];
            if (dto.ParentId.HasValue && byId.TryGetValue(dto.ParentId.Value, out var parent))
                parent.Children.Add(node);
            else
                roots.Add(node);
        }

        foreach (var node in byId.Values)
            SortChildren(node);

        return roots.OrderBy(n => n.DisplayName).ToList();
    }

    private static void SortChildren(GenreTargetNodeVm node) {
        var sorted = node.Children.OrderBy(c => c.DisplayName).ToList();
        node.Children.Clear();
        foreach (var child in sorted)
            node.Children.Add(child);
    }
}
