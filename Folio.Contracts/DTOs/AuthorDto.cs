// Folio.Contracts/DTOs/AuthorDto.cs

namespace Folio.Contracts.DTOs;

public sealed record AuthorDto(
    long AuthorId,
    string? FirstName,
    string LastName,
    string? MiddleName,
    int BookCount,
    AuthorRating? Rating = null) {
    public string FullName => string.IsNullOrWhiteSpace(MiddleName)
        ? $"{LastName} {FirstName}"
        : $"{LastName} {FirstName} {MiddleName}";
}
