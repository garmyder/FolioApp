// Folio.Application.Organizing/Rules/IRenamingRuleFactory.cs

using Folio.Contracts.Organizing;

namespace Folio.Application.Organizing;

/// <summary>
/// Builds executable renaming rules and rule chains from their serializable definitions.
/// </summary>
internal interface IRenamingRuleFactory {
    IRenamingRule Create(RuleDefinition definition);

    /// <summary>
    /// Builds the folder-path rule chain, appending the mandatory path sanitizer as the final step.
    /// </summary>
    IRenamingRule CreateFolderPathChain(IEnumerable<RuleDefinition> definitions);

    /// <summary>
    /// Builds the file-name rule chain, appending the mandatory segment sanitizer as the final step.
    /// </summary>
    IRenamingRule CreateFileNameChain(IEnumerable<RuleDefinition> definitions);
}
