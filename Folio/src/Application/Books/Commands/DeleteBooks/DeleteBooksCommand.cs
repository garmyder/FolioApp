// src/Application/Books/Commands/DeleteBooks/DeleteBooksCommand.cs

using MediatR;

namespace Folio.Application.Books.Commands.DeleteBooks;

/// <summary>
/// Deletes one or more books by their IDs.
/// Authors left with zero books after deletion are removed as well
/// to maintain referential integrity.
/// </summary>
/// <param name="BookIds">IDs of books to delete.</param>
/// <param name="DeleteFiles">
/// When <c>true</c>, the physical zip archive on disk is also deleted
/// (path extracted from the Calibre-style "{zip}::{entry}" FilePath).
/// </param>
public sealed record DeleteBooksCommand(IReadOnlyList<long> BookIds, bool DeleteFiles = false)
    : IRequest<DeleteBooksResult>;

/// <summary>Result returned by <see cref="DeleteBooksCommand"/>.</summary>
/// <param name="DeletedBookCount">Number of books removed from the database.</param>
/// <param name="DeletedAuthorIds">
/// IDs of authors removed because they had no remaining books after the deletion.
/// </param>
public sealed record DeleteBooksResult(int DeletedBookCount, IReadOnlyList<long> DeletedAuthorIds);
