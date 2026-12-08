// src/Application/Authors/Commands/RenameAuthor/AuthorRenameResult.cs

namespace Folio.Application.Authors.Commands.RenameAuthor;

/// <summary>
/// Outcome of a best-effort author rename operation across the book catalog.
/// Per-book failure details are written to the log; only counts are surfaced here,
/// consistent with MergeAuthorsResult.
/// </summary>
/// <param name="TotalBookCount">Total number of books associated with the author.</param>
/// <param name="FileSyncFailedCount">Number of books whose file could not be updated.</param>
public sealed record AuthorRenameResult(int TotalBookCount, int FileSyncFailedCount);
