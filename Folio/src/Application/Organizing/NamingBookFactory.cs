// src/Application/Organizing/NamingBookFactory.cs

using System.IO;
using Folio.Core.Domain;

namespace Folio.Application.Organizing;

/// <summary>Builds <see cref="NamingBook"/> from a library book or from freshly parsed metadata.</summary>
internal static class NamingBookFactory {
    /// <summary>Maps a library book; its Authors, Series and Language navigations must be loaded.</summary>
    public static NamingBook FromBook(Book book) => new(
        book.Title,
        [.. book.Authors.Select(a => new NamingAuthor(a.FirstName, a.LastName, a.MiddleName))],
        book.Series?.SeriesName,
        book.SeriesNumber,
        book.Language?.Code);

    /// <summary>Maps parsed metadata of a file that is not in the library yet.</summary>
    /// <param name="metadata">Metadata read from the file.</param>
    /// <param name="sourceFileName">File (or archive entry) name, used when the file has no title.</param>
    public static NamingBook FromMetadata(BookMetadata metadata, string sourceFileName) => new(
        // Same fallback the import applies when the file carries no title.
        string.IsNullOrWhiteSpace(metadata.Title) ? Path.GetFileNameWithoutExtension(sourceFileName) : metadata.Title,
        [.. metadata.Authors.Select(ToNamingAuthor).DistinctBy(AuthorKey)],
        metadata.SeriesName,
        metadata.SeriesNumber,
        metadata.Language);

    private static NamingAuthor ToNamingAuthor(AuthorMetadata meta) {
        var (firstName, lastName) = Author.NormalizeNames(meta.FirstName, meta.LastName);
        return new NamingAuthor(firstName, lastName, meta.MiddleName);
    }

    // Mirrors AuthorCache's key: authors the import merges into one are one here too.
    private static (string LastName, string? FirstName) AuthorKey(NamingAuthor author) =>
        (author.LastName.ToLowerInvariant(), author.FirstName?.ToLowerInvariant());
}
