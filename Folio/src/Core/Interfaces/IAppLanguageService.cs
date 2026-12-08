// Folio.Core/Interfaces/IAppLanguageService.cs

namespace Folio.Core.Interfaces;

public interface IAppLanguageService {
    /// <summary>Current UI language code (e.g. "en", "uk", "ru").</summary>
    string CurrentLanguage { get; }

    /// <summary>Raised when the language changes.</summary>
    event Action LanguageChanged;

    /// <summary>Sets the current UI language.</summary>
    void SetLanguage(string languageCode);
}
