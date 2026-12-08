// Folio.Formats.Mobi/Kf8/Writing/TocItem.cs

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>An entry of the table of contents as the book declares it: a label and the document (and anchor) it points to.</summary>
internal readonly record struct TocItem(string Label, string Path, string? Anchor);

/// <summary>An entry placed in the markup flow: the document it belongs to, the anchor offset inside its fragment and its start in the flow.</summary>
internal readonly record struct TocPoint(int Start, int Document, int Offset, string Label);
