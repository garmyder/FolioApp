// Folio.Naming/ITransliterator.cs

namespace Folio.Naming;

public interface ITransliterator {
    string Transliterate(string text, string? languageCode = null);
}
