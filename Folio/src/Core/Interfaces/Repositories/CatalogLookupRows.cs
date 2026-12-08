// src/Core/Interfaces/Repositories/CatalogLookupRows.cs

namespace Folio.Core.Interfaces.Repositories;

/// <summary>An author's id and the parts of the name, nothing else: a light row for matching names in memory.</summary>
public sealed record AuthorNameRow(long AuthorId, string? FirstName, string LastName, string? MiddleName);

/// <summary>A book's title with the ids of all its authors, no cover or annotation: a light row for matching titles.</summary>
public sealed record BookTitleRow(string Title, IReadOnlyList<long> AuthorIds);
