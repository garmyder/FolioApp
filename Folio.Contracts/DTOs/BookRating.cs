// Folio.Contracts/DTOs/BookRating.cs

namespace Folio.Contracts.DTOs;

/// <summary>
/// Subjective reader's rating of a single book. Numeric values are persisted
/// (and match the legacy 1-5 star scale), so never renumber them; higher means better.
/// </summary>
public enum BookRating {
    Poor = 1,
    Bland = 2,
    Readable = 3,
    Interesting = 4,
    Excellent = 5
}
