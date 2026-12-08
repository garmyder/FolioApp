// Folio.Contracts/DTOs/AuthorRating.cs

namespace Folio.Contracts.DTOs;

/// <summary>
/// Subjective reader's rating of an author as a whole. Numeric values are persisted,
/// so never renumber them; higher means better.
/// </summary>
public enum AuthorRating {
    Poor = 1,
    Bland = 2,
    Readable = 3,
    Interesting = 4,
    Excellent = 5
}
