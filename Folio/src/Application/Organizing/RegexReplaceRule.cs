// Folio.Application.Organizing/Rules/RegexReplaceRule.cs

using System.Text.RegularExpressions;
using Folio.Application.Organizing.Rules;

namespace Folio.Application.Organizing;

/// <summary>
/// Replaces text in the current value matching a regular expression pattern.
/// A match timeout guards against catastrophic backtracking in user-authored patterns.
/// </summary>
internal sealed class RegexReplaceRule : IRenamingRule {
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(1);

    private readonly Regex _regex;
    private readonly string _replacement;
    private readonly string _pattern;

    public RegexReplaceRule(string pattern, string replacement) {
        _pattern = pattern;
        _replacement = replacement;
        _regex = new Regex(pattern, RegexOptions.Compiled, MatchTimeout);
    }

    public string Description => $"Regex replace: \"{_pattern}\" -> \"{_replacement}\"";

    public RuleResult Apply(RenamingContext context) {
        try {
            return RuleResult.Ok(_regex.Replace(context.CurrentValue, _replacement));
        } catch (RegexMatchTimeoutException) {
            return RuleResult.Fail(context.CurrentValue, $"Pattern \"{_pattern}\" timed out — check for catastrophic backtracking.");
        }
    }
}
