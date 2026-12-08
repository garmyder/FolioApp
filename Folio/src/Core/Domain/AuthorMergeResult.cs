// Folio.Core/Domain/AuthorMergeResult.cs

using Folio.Formats.Abstractions;

namespace Folio.Core.Domain;

/// <summary>
/// Result of <see cref="Interfaces.Repositories.IAuthorRepository.MergeAsync"/>,
/// carrying enough context for callers to also sync and relocate the physical files of affected books.
/// </summary>
/// <param name="TargetOwnFilePaths">
/// Stored file paths of the target's books that were NOT co-authored with the source
/// (captured before the merge) — used to locate the target author's folder.
/// </param>
public sealed record AuthorMergeResult(
    AuthorNameSnapshot Source,
    AuthorNameSnapshot Target,
    IReadOnlyList<AuthorMergeBookImpact> AffectedBooks,
    IReadOnlyList<string> TargetOwnFilePaths);

/// <summary>Author name as it existed at merge time (captured before the source entity is deleted).</summary>
public sealed record AuthorNameSnapshot(string? FirstName, string LastName, string? MiddleName);

/// <summary>One book affected by an author merge.</summary>
/// <param name="TargetAlreadyPresent">
/// True when the book was already co-authored by the target — the source's file entry
/// should be removed rather than renamed, to avoid a duplicate author tag.
/// </param>
/// <param name="FilePath">Stored file path of the book as it was at merge time.</param>
public sealed record AuthorMergeBookImpact(
    long BookId, FormatId Format, bool TargetAlreadyPresent, string FilePath);
