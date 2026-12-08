// Folio.Formats.Fb2/Epub/NoteCatalog.cs

namespace Folio.Formats.Fb2.Epub;

/// <summary>A footnote that is stored in the notes document of the package.</summary>
internal sealed record EpubNote(string Id, string Text);

/// <summary>Collects the notes that the text refers to, in the order of their first reference.</summary>
internal sealed class NoteCatalog(IReadOnlyDictionary<string, string> notes) {
    private readonly Dictionary<string, string> _ids = new(StringComparer.Ordinal);
    private readonly List<EpubNote> _items = [];

    public IReadOnlyList<EpubNote> Items => _items;

    /// <summary>Returns the element id of the note, or null when the book has no such note (e.g. a link to a section).</summary>
    public string? Reference(string noteId) {
        if (_ids.TryGetValue(noteId, out var id)) return id;
        if (!notes.TryGetValue(noteId, out var text)) return null;

        id = $"note{_items.Count + 1}";
        _ids[noteId] = id;
        _items.Add(new EpubNote(id, text));

        return id;
    }
}
