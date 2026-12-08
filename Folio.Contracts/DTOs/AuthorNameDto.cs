// Folio.Contracts/DTOs/AuthorNameDto.cs

namespace Folio.Contracts.DTOs;

/// <summary>
/// Structured author name as it appears in a book's source file metadata (e.g. FB2 &lt;author&gt;).
/// Written verbatim to the physical file; does not resolve or affect Author DB entities.
/// Use IBookMetadataApi.RenameAuthorAsync to update a known Author entity instead.
/// </summary>
public sealed record AuthorNameDto(string? FirstName, string? LastName, string? MiddleName);
