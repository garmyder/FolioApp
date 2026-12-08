// src/Infrastructure/Scanning/Writers/Fb2TitleInfoWriter.cs

using System.IO;
using System.Xml.Linq;
using Folio.Contracts.DTOs;
using Folio.Core.Interfaces;

namespace Folio.Infrastructure.Scanning.Writers;

/// <summary>
/// Rewrites the &lt;title-info&gt; block of an FB2 document, preserving every other byte
/// of the file untouched (publish-info, annotation, body, binary cover data) — including
/// bytes that aren't themselves valid XML under the detected encoding, since only the
/// isolated &lt;title-info&gt; slice is ever decoded/parsed.
/// </summary>
internal sealed class Fb2TitleInfoWriter(IEncodingDetector encodingDetector) {
    public async Task<byte[]> BuildUpdatedDocumentAsync(
        string sourcePath, BookTitleMetadataDto metadata, CancellationToken ct = default) {
        var encoding = encodingDetector.DetectFile(sourcePath);
        var rawBytes = await File.ReadAllBytesAsync(sourcePath, ct);
        var fullText = encoding.GetString(rawBytes);

        var slice = Fb2TitleInfoFragment.ExtractSlice(fullText)
                     ?? throw new InvalidOperationException("The file has no <title-info> block to update.");
        var titleInfo = Fb2TitleInfoFragment.Parse(fullText, slice);

        // Point update — unchanged mutation logic, now scoped to an isolated element.
        UpdateGenres(titleInfo, metadata.Genres);
        UpdateAuthors(titleInfo, metadata.Authors);
        UpdateTitle(titleInfo, metadata.Title);
        UpdateLanguage(titleInfo, metadata.Language);
        UpdateSequence(titleInfo, metadata.SeriesName, metadata.SeriesNumber);

        var updatedSliceBytes = encoding.GetBytes(Fb2TitleInfoFragment.Serialize(titleInfo));

        return Fb2ByteSplicer.Splice(rawBytes, fullText, encoding, slice.Start, slice.End, updatedSliceBytes);
    }

    // ── Point-edit mutations (unchanged) ────────────────────────────────

    private static void UpdateTitle(XElement titleInfo, string title) {
        var titleEl = titleInfo.Element(Fb2Elements.BookTitle);
        if (titleEl != null) {
            titleEl.Value = title;
        } else {
            var lastAuthor = titleInfo.Elements(Fb2Elements.Author).LastOrDefault();
            if (lastAuthor != null) lastAuthor.AddAfterSelf(new XElement(Fb2Elements.BookTitle, title));
            else titleInfo.AddFirst(new XElement(Fb2Elements.BookTitle, title));
        }
    }

    private static void UpdateGenres(XElement titleInfo, IReadOnlyList<string> genres) {
        var existingGenres = titleInfo.Elements(Fb2Elements.Genre).ToList();

        var i = 0;
        for (; i < Math.Min(existingGenres.Count, genres.Count); i++) {
            existingGenres[i].Value = genres[i];
        }

        if (genres.Count > existingGenres.Count) {
            var anchor = existingGenres.LastOrDefault();
            for (; i < genres.Count; i++) {
                var newGenre = new XElement(Fb2Elements.Genre, genres[i]);
                if (anchor != null) {
                    anchor.AddAfterSelf(newGenre);
                } else {
                    titleInfo.AddFirst(newGenre);
                }

                anchor = newGenre;
            }
        } else if (existingGenres.Count > genres.Count) {
            for (; i < existingGenres.Count; i++) {
                existingGenres[i].Remove();
            }
        }
    }

    private static void UpdateAuthors(XElement titleInfo, IReadOnlyList<AuthorNameDto> authors) {
        var existingAuthors = titleInfo.Elements(Fb2Elements.Author).ToList();

        var i = 0;
        for (; i < Math.Min(existingAuthors.Count, authors.Count); i++) {
            UpdateAuthorElement(existingAuthors[i], authors[i]);
        }

        if (authors.Count > existingAuthors.Count) {
            var anchor = existingAuthors.LastOrDefault() ?? titleInfo.Elements(Fb2Elements.Genre).LastOrDefault();
            for (; i < authors.Count; i++) {
                var newAuthor = new XElement(Fb2Elements.Author);
                UpdateAuthorElement(newAuthor, authors[i]);

                if (anchor != null) {
                    anchor.AddAfterSelf(newAuthor);
                } else {
                    titleInfo.AddFirst(newAuthor);
                }

                anchor = newAuthor;
            }
        } else if (existingAuthors.Count > authors.Count) {
            for (; i < existingAuthors.Count; i++) {
                existingAuthors[i].Remove();
            }
        }
    }

    private static void UpdateAuthorElement(XElement authorEl, AuthorNameDto dto) {
        SetOrUpdateChild(authorEl, Fb2Elements.FirstName, dto.FirstName);
        SetOrUpdateChild(authorEl, Fb2Elements.MiddleName, dto.MiddleName);
        SetOrUpdateChild(authorEl, Fb2Elements.LastName, dto.LastName);
    }

    private static void SetOrUpdateChild(XElement parent, XName localName, string? value) {
        var child = parent.Element(localName);
        if (string.IsNullOrWhiteSpace(value)) {
            child?.Remove();
        } else {
            if (child != null) child.Value = value;
            else parent.Add(new XElement(localName, value));
        }
    }

    private static void UpdateLanguage(XElement titleInfo, string? language) {
        var langEl = titleInfo.Element(Fb2Elements.Lang);
        if (string.IsNullOrWhiteSpace(language)) {
            langEl?.Remove();
        } else {
            if (langEl != null) langEl.Value = language;
            else {
                var anchor = titleInfo.Element(Fb2Elements.BookTitle);
                if (anchor != null) anchor.AddAfterSelf(new XElement(Fb2Elements.Lang, language));
                else titleInfo.Add(new XElement(Fb2Elements.Lang, language));
            }
        }
    }

    private static void UpdateSequence(XElement titleInfo, string? seriesName, string? seriesNumber) {
        var seqEl = titleInfo.Element(Fb2Elements.Sequence);
        if (string.IsNullOrWhiteSpace(seriesName) && string.IsNullOrWhiteSpace(seriesNumber)) {
            seqEl?.Remove();
            return;
        }

        if (seqEl == null) {
            seqEl = new XElement(Fb2Elements.Sequence);
            titleInfo.Add(seqEl);
        }

        if (!string.IsNullOrWhiteSpace(seriesName)) seqEl.SetAttributeValue(Fb2Elements.NameAttribute, seriesName);
        else seqEl.Attribute(Fb2Elements.NameAttribute)?.Remove();

        if (!string.IsNullOrWhiteSpace(seriesNumber)) seqEl.SetAttributeValue(Fb2Elements.NumberAttribute, seriesNumber);
        else seqEl.Attribute(Fb2Elements.NumberAttribute)?.Remove();
    }

    // src/Infrastructure/Scanning/Writers/Fb2TitleInfoWriter.cs (додається до існуючого класу)

    /// <summary>
    /// Rewrites a single author's name within the &lt;title-info&gt; block, matching by
    /// normalized first + last name only (middle name and letter case/whitespace are ignored
    /// when locating the entry). Co-authors and every other element are left untouched.
    /// Throws if no matching author entry is found.
    /// </summary>
    public async Task<byte[]> BuildRenamedAuthorDocumentAsync(
        string sourcePath, AuthorNameDto oldName, AuthorNameDto newName, CancellationToken ct = default) {
        var encoding = encodingDetector.DetectFile(sourcePath);
        var rawBytes = await File.ReadAllBytesAsync(sourcePath, ct);
        var fullText = encoding.GetString(rawBytes);

        var slice = Fb2TitleInfoFragment.ExtractSlice(fullText)
                    ?? throw new InvalidOperationException("The file has no <title-info> block to update.");
        var titleInfo = Fb2TitleInfoFragment.Parse(fullText, slice);

        var authorEl = titleInfo.Elements(Fb2Elements.Author)
                           .FirstOrDefault(el => MatchesAuthor(el, oldName))
                       ?? throw new InvalidOperationException(
                           $"No matching author entry found for '{oldName.FirstName} {oldName.LastName}'.");

        UpdateAuthorElement(authorEl, newName);

        var updatedSliceBytes = encoding.GetBytes(Fb2TitleInfoFragment.Serialize(titleInfo));
        return Fb2ByteSplicer.Splice(rawBytes, fullText, encoding, slice.Start, slice.End, updatedSliceBytes);
    }

    /// <summary>
    /// Matches an author entry by normalized first + last name. Handles a known FB2 source
    /// asymmetry where a single pen name is stored interchangeably in either &lt;first-name&gt;
    /// or &lt;last-name&gt; (with the other left empty) — when both sides collapse to exactly
    /// one non-empty name part, that part is compared regardless of which slot holds it.
    /// </summary>
    private static bool MatchesAuthor(XElement authorEl, AuthorNameDto name) {
        var fileFirst = NormalizeForMatch(authorEl.Element(Fb2Elements.FirstName)?.Value);
        var fileLast = NormalizeForMatch(authorEl.Element(Fb2Elements.LastName)?.Value);
        var oldFirst = NormalizeForMatch(name.FirstName);
        var oldLast = NormalizeForMatch(name.LastName);

        if (fileFirst == oldFirst && fileLast == oldLast)
            return true;

        var fileParts = new[] { fileFirst, fileLast }.Where(p => p.Length > 0).ToList();
        var oldParts = new[] { oldFirst, oldLast }.Where(p => p.Length > 0).ToList();

        return fileParts.Count == 1 && oldParts.Count == 1 && fileParts[0] == oldParts[0];
    }

    private static string NormalizeForMatch(string? value) =>
        (value ?? string.Empty).Trim().ToUpperInvariant();
}
