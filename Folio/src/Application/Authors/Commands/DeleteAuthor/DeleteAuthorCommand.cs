// src/Application/Authors/Commands/DeleteAuthor/DeleteAuthorsCommand.cs

using MediatR;

namespace Folio.Application.Authors.Commands.DeleteAuthor;

/// <summary>
/// Deletes a batch of authors. A book is removed entirely only when ALL of its authors
/// are in the batch; otherwise the batch authors are simply detached from it, leaving
/// the book with its remaining author(s) intact. A single-id batch reproduces the
/// original "delete one author" behavior exactly.
/// </summary>
/// <param name="AuthorIds">Ids of authors to delete — target author plus any co-authors chosen for cascade.</param>
/// <param name="DeleteFiles">When true, physical files of fully-removed books are also deleted.</param>
public sealed record DeleteAuthorsCommand(IReadOnlyList<long> AuthorIds, bool DeleteFiles = false)
    : IRequest<DeleteAuthorsResult>;

public sealed record DeleteAuthorsResult(
    IReadOnlyList<long> DeletedAuthorIds,
    IReadOnlyList<long> DeletedBookIds,
    IReadOnlyList<long> DetachedBookIds);
