// Folio.Contracts/GenreStatus.cs

namespace Folio.Contracts;

public enum GenreStatus {
    /// <summary>Seeded from the built-in reference list. Always trusted, never shown as "unrecognized".</summary>
    System,

    /// <summary>Discovered during import; code didn't match any known genre or alias.</summary>
    Unverified,

    /// <summary>Unverified genre confirmed by the user via the review UI.</summary>
    Verified,

    /// <summary>
    /// Registered as an alternative code for another canonical genre (see <see cref="Folio.Core.Domain.GenreAlias"/>).
    /// The row is kept — not deleted — so already-imported books keep a valid genre reference;
    /// this status only removes it from the "needs mapping" queue.
    /// </summary>
    Aliased
}
