// Folio.PluginApi/BatchOperationResult.cs

namespace Folio.PluginApi;

/// <summary>
/// Aggregated outcome of a batch operation performed over multiple books.
/// Each book is processed independently; a failure for one does not abort the rest.
/// </summary>
public sealed class BatchOperationResult {
    private readonly Dictionary<long, OperationResult> _results;

    public BatchOperationResult(IReadOnlyDictionary<long, OperationResult> results) =>
        _results = new Dictionary<long, OperationResult>(results);

    public IReadOnlyDictionary<long, OperationResult> Results => _results;
    public bool AllSucceeded => _results.Values.All(r => r.Success);

    public IReadOnlyList<long> FailedBookIds =>
        _results.Where(kv => !kv.Value.Success).Select(kv => kv.Key).ToList();
}
