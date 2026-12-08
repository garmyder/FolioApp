// src/Application/Authors/Commands/MergeAuthors/MergeAuthorsCommand.cs

using MediatR;

namespace Folio.Application.Authors.Commands.MergeAuthors;

/// <summary>Merges <see cref="SourceAuthorId"/> into <see cref="TargetAuthorId"/>.
/// All books move to the target; the source author is deleted from the DB and,
/// where possible, its name is also updated in each affected book's physical file.</summary>
public sealed record MergeAuthorsCommand(long SourceAuthorId, long TargetAuthorId)
    : IRequest<MergeAuthorsResult>;

/// <summary>Result of a completed author merge.</summary>
/// <param name="MovedBookCount">Number of books reassigned from source to target.</param>
/// <param name="FileSyncFailedCount">
/// Number of affected books whose physical file could not be updated with the new
/// author name. The DB merge still succeeded for these books.
/// </param>
/// <param name="FileMoveFailedCount">
/// Number of affected books whose file could not be moved into the target author's folder
/// (e.g. a file with the same name already exists there). Such books stay where they were.
/// </param>
public sealed record MergeAuthorsResult(int MovedBookCount, int FileSyncFailedCount, int FileMoveFailedCount);
