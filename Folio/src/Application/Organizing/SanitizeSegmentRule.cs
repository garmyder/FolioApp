// Folio.Application.Organizing/Rules/SanitizeSegmentRule.cs

using Folio.Application.Organizing.Rules;
using Folio.Naming;

namespace Folio.Application.Organizing;

/// <summary>
/// Terminal rule for the file-name chain: sanitizes a single path segment.
/// Always appended by the rule-set builder — never exposed as a user-editable step.
/// </summary>
internal sealed class SanitizeSegmentRule : IRenamingRule {
    public string Description => "Sanitize file name";

    public RuleResult Apply(RenamingContext context) =>
        RuleResult.Ok(PathSanitizer.SanitizeSegment(context.CurrentValue));
}
