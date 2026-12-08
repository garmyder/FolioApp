// Folio.Formats.Abstractions/FormatDescriptor.cs

namespace Folio.Formats.Abstractions;

/// <summary>A book format handled by a module: its code, display name and file extensions (lowercase, with a dot).</summary>
/// <remarks>Compound extensions such as ".kepub.epub" are allowed; the longest matching extension wins.</remarks>
public sealed record FormatDescriptor(FormatId Id, string DisplayName, IReadOnlyList<string> Extensions);
