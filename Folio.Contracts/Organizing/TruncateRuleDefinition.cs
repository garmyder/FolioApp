// Folio.Plugins.FileOrganizer/Rules/Definitions/TruncateRuleDefinition.cs

namespace Folio.Contracts.Organizing;

public sealed record TruncateRuleDefinition(int MaxLength, string Suffix = "") : RuleDefinition;
