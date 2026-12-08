// Folio.Plugins.Reader/ReadingPosition.cs

namespace Folio.Plugins.Reader;

/// <summary>Remembered place in a book: chapter plus relative position inside it (independent of typography).</summary>
public sealed class ReadingPosition {
    public int Chapter { get; set; }

    /// <summary>0 = first page of the chapter, 1 = last page.</summary>
    public double Fraction { get; set; }

    public DateTime UpdatedUtc { get; set; }
}
