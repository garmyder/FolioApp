// src/UI/ViewModels/NamingRules/RuleTypeKind.cs

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// Identifies a selectable rule type for the "add rule" UI.
/// </summary>
public enum RuleTypeKind {
    RegexReplace,
    PlaceholderTemplate,
    CaseTransform,
    Truncate,
    Transliterate,
    Sanitize
}
