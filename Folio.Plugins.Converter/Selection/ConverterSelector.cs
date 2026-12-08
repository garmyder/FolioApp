// Folio.Plugins.Converter/Selection/ConverterSelector.cs

using Folio.Contracts;
using Folio.Plugins.Converter.Abstractions;

namespace Folio.Plugins.Converter.Selection;

public sealed record ConversionStep(IBookConverter Converter, ConversionRoute Route);

/// <summary>Ordered chain of conversion steps from the source format to the target format.</summary>
public sealed record ConversionPlan(IReadOnlyList<ConversionStep> Steps) {
    /// <summary>Priority of the converter that produces the target format.</summary>
    public int ProducerPriority => Steps[^1].Converter.Priority;

    public int TotalPriority => Steps.Sum(s => s.Converter.Priority);
    public string Description => string.Join(" → ", Steps.Select(s => s.Converter.DisplayName));
}

/// <summary>Builds ranked conversion plans from the routes of available converters.</summary>
public sealed class ConverterSelector(IEnumerable<IBookConverter> converters) {
    private const int MaxSteps = 2;

    // Intermediate results may only be EPUB: other bridges (AZW3, MOBI, KFX) would lose data.
    private const BookFormat BridgeFormat = BookFormat.Epub;

    private readonly IReadOnlyList<ConversionStep> _edges = converters
        .Where(c => c.IsAvailable)
        .SelectMany(c => c.Routes.Select(r => new ConversionStep(c, r)))
        .ToList();

    /// <summary>
    /// Returns plans best first: the producer of the target format decides by priority,
    /// then fewer steps, then total priority; registration order breaks the remaining ties.
    /// </summary>
    public IReadOnlyList<ConversionPlan> GetPlans(BookFormat source, BookFormat target) =>
        Search(source, target, MaxSteps, [])
            .Select(steps => new ConversionPlan(steps))
            .OrderByDescending(plan => plan.ProducerPriority)
            .ThenBy(plan => plan.Steps.Count)
            .ThenByDescending(plan => plan.TotalPriority)
            .ToList();

    /// <summary>Returns every format that at least one available converter can produce.</summary>
    public IReadOnlyList<BookFormat> GetTargetFormats() =>
        _edges.Select(e => e.Route.To).Distinct().ToList();

    private IEnumerable<IReadOnlyList<ConversionStep>> Search(
        BookFormat from, BookFormat target, int stepsLeft, IReadOnlyList<ConversionStep> path) {
        if (stepsLeft == 0) yield break;

        foreach (var edge in _edges.Where(e => e.Route.From == from)) {
            IReadOnlyList<ConversionStep> next = [.. path, edge];
            if (edge.Route.To == target) {
                yield return next;
            } else if (edge.Route.To == BridgeFormat) {
                foreach (var plan in Search(edge.Route.To, target, stepsLeft - 1, next)) yield return plan;
            }
        }
    }
}
