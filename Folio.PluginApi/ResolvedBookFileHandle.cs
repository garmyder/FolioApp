// Folio.PluginApi/ResolvedBookFileHandle.cs

namespace Folio.PluginApi;

/// <summary>
/// A real, on-disk path to a book's source file, safe to pass to external tools.
/// For archive-embedded books this wraps a temporary extracted copy —
/// disposing deletes it; for plain files, disposal is a no-op.
/// </summary>
public sealed class ResolvedBookFileHandle(string path, Func<ValueTask> disposeAsync) : IAsyncDisposable {
    public string Path { get; } = path;
    public ValueTask DisposeAsync() => disposeAsync();
}
