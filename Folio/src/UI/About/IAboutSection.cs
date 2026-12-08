// src/UI/About/IAboutSection.cs

namespace Folio.UI.About;

/// <summary>A single label/value row of the About window.</summary>
public sealed record AboutEntry(string Label, string Value);

/// <summary>
/// A titled group of rows shown in the About window.
/// A new group is added by registering one more implementation in DI.
/// </summary>
public interface IAboutSection {
    string Title { get; }

    /// <summary>Returns the rows of this section; async to allow database or plugin queries later.</summary>
    ValueTask<IReadOnlyList<AboutEntry>> GetEntriesAsync(CancellationToken ct = default);
}
