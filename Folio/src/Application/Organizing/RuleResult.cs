// Folio.Application.Organizing/Rules/RuleResult.cs

namespace Folio.Application.Organizing;

/// <summary>
/// Outcome of applying a single renaming rule: either a transformed value, or an error
/// that should surface in the preview instead of silently producing a broken path.
/// </summary>
internal sealed class RuleResult {
    public bool Success { get; }
    public string Value { get; }
    public string? Error { get; }

    private RuleResult(bool success, string value, string? error) {
        Success = success;
        Value = value;
        Error = error;
    }

    public static RuleResult Ok(string value) => new(true, value, null);
    public static RuleResult Fail(string currentValue, string error) => new(false, currentValue, error);
}
