// Folio.Plugins.Converter/Fb2AuthorNameNormalizer.cs

using System.IO;
using System.Xml.Linq;

namespace Folio.Plugins.Converter;

/// <summary>
/// Works around an fb2c.exe quirk: an author given only via &lt;first-name&gt;
/// (with an empty &lt;last-name&gt;) is silently dropped from the exported EXTH
/// author tag, while the same value placed in &lt;last-name&gt; is preserved
/// correctly. This produces a normalized copy of the source FB2 with such
/// authors rewritten — the user's original library file is never modified.
/// </summary>
internal static class Fb2AuthorNameNormalizer {
    /// <summary>
    /// Returns a path to a normalized copy of the FB2 file placed in <paramref name="workDir"/>
    /// if any author needed fixing, or the original <paramref name="sourceFb2Path"/> unchanged
    /// if nothing needed rewriting (including on any parse failure — best effort only).
    /// </summary>
    public static string EnsureNormalized(string sourceFb2Path, string workDir) {
        try {
            var document = XDocument.Load(sourceFb2Path, LoadOptions.PreserveWhitespace);

            var titleInfo = document.Descendants().FirstOrDefault(e => e.Name.LocalName == "title-info");
            if (titleInfo is null)
                return sourceFb2Path;

            var authors = titleInfo.Elements().Where(e => e.Name.LocalName == "author").ToList();
            var changed = false;

            foreach (var author in authors) {
                var firstName = author.Elements().FirstOrDefault(e => e.Name.LocalName == "first-name");
                var lastName = author.Elements().FirstOrDefault(e => e.Name.LocalName == "last-name");

                var firstValue = firstName?.Value.Trim();
                var lastValue = lastName?.Value.Trim();

                // Only fix the specific asymmetric case: pen name in first-name,
                // last-name empty or missing. A normal "First Last" author, or a
                // nickname-only author, is left untouched.
                if (string.IsNullOrEmpty(firstValue) || !string.IsNullOrEmpty(lastValue))
                    continue;

                if (lastName is not null)
                    lastName.Value = firstValue;
                else
                    author.Add(new XElement(firstName!.Name.Namespace + "last-name", firstValue));

                firstName!.Value = string.Empty;
                changed = true;
            }

            if (!changed)
                return sourceFb2Path;

            var normalizedPath = Path.Combine(workDir, Path.GetFileName(sourceFb2Path));
            document.Save(normalizedPath, SaveOptions.DisableFormatting);
            return normalizedPath;
        } catch {
            // Malformed FB2 or unexpected structure — fall back to the original
            // file rather than failing the whole conversion over a best-effort fix.
            return sourceFb2Path;
        }
    }
}
