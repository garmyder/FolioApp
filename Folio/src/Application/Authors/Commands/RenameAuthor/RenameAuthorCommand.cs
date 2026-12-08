// src/Application/Authors/Commands/RenameAuthor/RenameAuthorCommand.cs

using MediatR;

namespace Folio.Application.Authors.Commands.RenameAuthor;

/// <summary>
/// Renames an author's first, last and middle name across the database
/// and every book file that references them (including co-authored books,
/// where only the matching author entry is updated).
/// </summary>
/// <param name="AuthorId">Identifier of the author to rename.</param>
/// <param name="NewFirstName">New first name.</param>
/// <param name="NewLastName">New last name.</param>
/// <param name="NewMiddleName">New middle name. Not used for matching author entries in book files.</param>
/// <param name="Progress">Optional callback reporting how many of the author's book files have been processed.</param>
public sealed record RenameAuthorCommand(
    long AuthorId,
    string NewFirstName,
    string NewLastName,
    string? NewMiddleName,
    IProgress<AuthorRenameProgress>? Progress = null) : IRequest<AuthorRenameResult>;
