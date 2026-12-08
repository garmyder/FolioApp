// Folio.PluginApi/IBookOpenApi.cs

using Folio.Contracts;

namespace Folio.PluginApi;

/// <summary>Opens a book on behalf of the host (e.g. on a double-click in the books grid).</summary>
public interface IBookOpenHandler {
    /// <summary>Returns true when this handler is able to open books of the given format.</summary>
    bool CanOpen(BookFormat format);

    /// <summary>Opens the book; reports its own failures to the user.</summary>
    Task OpenAsync(long bookId, CancellationToken ct = default);
}

/// <summary>Lets a plugin register itself as an opener of books.</summary>
public interface IBookOpenApi {
    /// <summary>Registers a handler; the first registered handler that accepts a format wins.</summary>
    void RegisterHandler(IBookOpenHandler handler);
}
