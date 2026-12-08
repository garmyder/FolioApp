// Folio.Plugins.FileOrganizer/Rules/Definitions/RuleDefinition.cs

using System.Text.Json.Serialization;

namespace Folio.Contracts.Organizing;

/// <summary>
/// Serializable configuration for a single renaming rule step. Polymorphic base for
/// System.Text.Json — each derived type persists with a "$type" discriminator.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(RegexReplaceRuleDefinition), "regexReplace")]
[JsonDerivedType(typeof(PlaceholderTemplateRuleDefinition), "placeholderTemplate")]
[JsonDerivedType(typeof(CaseTransformRuleDefinition), "caseTransform")]
[JsonDerivedType(typeof(TruncateRuleDefinition), "truncate")]
[JsonDerivedType(typeof(TransliterateRuleDefinition), "transliterate")]
[JsonDerivedType(typeof(SanitizeRuleDefinition), "sanitize")]
public abstract record RuleDefinition {
    public bool IsEnabled { get; init; } = true;
}
