// src/Core/Domain/AuthorMetadata.cs

namespace Folio.Core.Domain;

public sealed record AuthorMetadata(
    string? FirstName,
    string? LastName,
    string? MiddleName);
