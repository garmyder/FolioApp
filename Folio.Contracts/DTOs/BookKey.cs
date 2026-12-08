// Folio.Contracts/DTOs/BookKey.cs

namespace Folio.Contracts.DTOs;

/// <summary>A book as an outside source (for example an OPDS catalog) names it: the title and the author names.</summary>
/// <param name="Title">The title as the source gives it.</param>
/// <param name="Authors">Author names in the library's order: "Surname Name [Patronymic]".</param>
public sealed record BookKey(string Title, IReadOnlyList<string> Authors);
