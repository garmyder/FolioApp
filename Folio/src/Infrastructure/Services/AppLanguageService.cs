// Folio.Infrastructure/Services/AppLanguageService.cs

using Folio.Core.Interfaces;

namespace Folio.Infrastructure.Services;

internal sealed class AppLanguageService : IAppLanguageService {
    public string CurrentLanguage { get; private set; } = "en";

    public event Action? LanguageChanged;

    /// <summary>Sets the current language and notifies subscribers.</summary>
    public void SetLanguage(string languageCode) {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        if (CurrentLanguage == languageCode) return;
        CurrentLanguage = languageCode;
        LanguageChanged?.Invoke();
    }
}
