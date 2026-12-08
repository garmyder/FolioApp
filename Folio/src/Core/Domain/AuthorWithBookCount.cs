// src/Core/Domain/AuthorWithBookCount.cs

using Folio.Contracts.DTOs;

namespace Folio.Core.Domain;

/// <summary>
/// Lightweight projection for author listings — avoids loading full Book entities
/// (including large blobs like Cover) just to compute a per-author book count.
/// </summary>
public sealed record AuthorWithBookCount(
    long AuthorId,
    string? FirstName,
    string LastName,
    string? MiddleName,
    int BookCount,
    AuthorRating? Rating = null);
