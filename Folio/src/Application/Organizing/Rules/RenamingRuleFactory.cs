// src/Application/Organizing/Rules/RenamingRuleFactory.cs

using Folio.Contracts.Organizing;
using Folio.Naming;

namespace Folio.Application.Organizing.Rules;

/// <summary>
/// Default <see cref="IRenamingRuleFactory"/>, wiring placeholders and transliteration
/// into the rules that need them.
/// </summary>
internal sealed class RenamingRuleFactory(NamingPlaceholders placeholders, ITransliterator transliterator) : IRenamingRuleFactory {
    public IRenamingRule Create(RuleDefinition definition) => definition switch {
        RegexReplaceRuleDefinition d => new RegexReplaceRule(d.Pattern, d.Replacement),
        PlaceholderTemplateRuleDefinition d => new PlaceholderTemplateRule(d.Template, placeholders),
        CaseTransformRuleDefinition d => new CaseTransformRule(d.Transform),
        TruncateRuleDefinition d => new TruncateRule(d.MaxLength, d.Suffix),
        TransliterateRuleDefinition => new TransliterateRule(transliterator),
        _ => throw new NotSupportedException($"Unknown rule definition type: {definition.GetType().Name}")
    };

    public IRenamingRule CreateFolderPathChain(IEnumerable<RuleDefinition> definitions) =>
        new RuleChain([.. definitions.Where(d => d.IsEnabled).Select(d => d is SanitizeRuleDefinition ? new SanitizeRelativePathRule() : Create(d))]);

    public IRenamingRule CreateFileNameChain(IEnumerable<RuleDefinition> definitions) =>
        new RuleChain([.. definitions.Where(d => d.IsEnabled).Select(d => d is SanitizeRuleDefinition ? new SanitizeSegmentRule() : Create(d))]);
}
