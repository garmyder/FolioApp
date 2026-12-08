// Folio.Plugins.FileOrganizer/Rules/Definitions/RegexReplaceRuleDefinition.cs

namespace Folio.Contracts.Organizing;

public sealed record RegexReplaceRuleDefinition(string Pattern, string Replacement) : RuleDefinition;
