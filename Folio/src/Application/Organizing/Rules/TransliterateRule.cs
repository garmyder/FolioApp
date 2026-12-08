// src/Application/Organizing/Rules/TransliterateRule.cs

using Folio.Naming;

namespace Folio.Application.Organizing.Rules;

/// <summary>Transliterates non-Latin characters in the current value using the shared transliterator.</summary>
internal sealed class TransliterateRule(ITransliterator transliterator) : IRenamingRule {
    public string Description => "Transliterate";

    public RuleResult Apply(RenamingContext context) =>
        RuleResult.Ok(transliterator.Transliterate(context.CurrentValue, context.Book.Language));
}
