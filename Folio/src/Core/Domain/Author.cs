// Folio.Core/Domain/Author.cs

using Folio.Contracts.DTOs;

namespace Folio.Core.Domain;

public sealed class Author : ILibraryItem {
    public long AuthorId { get; private set; }
    public string? FirstName { get; internal set; }
    public string LastName { get; internal set; } = null!;
    public string? MiddleName { get; internal set; }
    /// <summary>Reader's rating of the author; null means the author is not rated.</summary>
    public AuthorRating? Rating { get; private set; }

    public ICollection<Book> Books { get; private set; } = [];

    public string Name => FormatName(FirstName, LastName, MiddleName);

    public LibraryItemType Type => LibraryItemType.Book;

    /// <summary>Required by EF Core.</summary>
    private Author() {
    }

    public Author(string? firstName, string? lastName, string? middleName = null) {
        (FirstName, LastName) = NormalizeNames(firstName, lastName);
        MiddleName = middleName;
    }

    /// <summary>
    /// Normalizes a raw first/last name pair per domain rules: trims whitespace, falls
    /// back to "Unknown" when both are missing, and treats a first-name-only input as
    /// a mononym (e.g. "Homer") by promoting it to LastName.
    /// Exposed so callers that must resolve/query an author BEFORE constructing one
    /// (e.g. AuthorCache's dedup lookup) apply the exact same rule — single source of truth.
    /// </summary>
    public static (string? FirstName, string LastName) NormalizeNames(string? firstName, string? lastName) {
        var fName = string.IsNullOrWhiteSpace(firstName) ? null : firstName.Trim();
        var lName = string.IsNullOrWhiteSpace(lastName) ? null : lastName.Trim();

        return (fName, lName) switch {
            (null, null) => (null, "Unknown"),
            (not null, null) => (null, fName!), // mononym: sole given name becomes LastName
            _ => (fName, lName!)
        };
    }

    /// <summary>
    /// Shared name-formatting logic, reused both by the <see cref="Name"/> property
    /// and by repository projections where EF Core cannot translate a computed property.
    /// </summary>
    public static string FormatName(string? firstName, string lastName, string? middleName) =>
        string.IsNullOrWhiteSpace(middleName)
            ? $"{lastName} {firstName}"
            : $"{lastName} {firstName} {middleName}";

    /// <summary>
    /// Renames this author, applying the same normalization rules as construction
    /// (trims whitespace, treats a first-name-only input as a mononym).
    /// </summary>
    public void Rename(string? firstName, string? lastName, string? middleName) {
        (FirstName, LastName) = NormalizeNames(firstName, lastName);
        MiddleName = string.IsNullOrWhiteSpace(middleName) ? null : middleName.Trim();
    }

    /// <summary>Sets or clears (null) the author's rating.</summary>
    public void SetRating(AuthorRating? rating) {
        if (rating is { } value && !Enum.IsDefined(value))
            throw new ArgumentOutOfRangeException(nameof(rating), rating, "Unknown author rating.");

        Rating = rating;
    }
}
