// Folio.Application.Organizing/Rules/IRenamingRule.cs

using Folio.Application.Organizing.Rules;

namespace Folio.Application.Organizing;

/// <summary>
/// A single transformation step in a renaming rule chain.
/// </summary>
internal interface IRenamingRule {
    /// <summary>
    /// Human-readable label shown in the rule editor and preview trace.
    /// </summary>
    string Description { get; }

    RuleResult Apply(RenamingContext context);
}
