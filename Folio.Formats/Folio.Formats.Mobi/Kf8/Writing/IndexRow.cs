// Folio.Formats.Mobi/Kf8/Writing/IndexRow.cs

namespace Folio.Formats.Mobi.Kf8.Writing;

/// <summary>A row of an index: its name and the values of the tags it carries (tag number to values).</summary>
internal sealed record IndexRow(string Name, IReadOnlyDictionary<int, int[]> Values);
