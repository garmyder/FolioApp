
// Folio.Application.Organizing/Rules/SanitizeRelativePathRule.cs

using Folio.Application.Organizing.Rules;
using Folio.Naming;

namespace Folio.Application.Organizing;

/// <summary>
/// Terminal rule for the folder-path chain: sanitizes a multi-segment relative path.
/// Always appended by the rule-set builder — never exposed as a user-editable step.
/// </summary>
internal sealed class SanitizeRelativePathRule : IRenamingRule {
    public string Description => "Sanitize folder path";

    public RuleResult Apply(RenamingContext context) =>
        RuleResult.Ok(PathSanitizer.SanitizeRelativePath(context.CurrentValue));
}
