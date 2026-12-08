// src/UI/ViewModels/NamingRules/NamingRulesVm.cs

using CommunityToolkit.Mvvm.ComponentModel;
using Folio.Contracts.Organizing;
using Folio.Core.Interfaces;

namespace Folio.UI.ViewModels.NamingRules;

/// <summary>
/// The Naming Rules window's content: the rule set list plus the one collision strategy that
/// governs every run (File Organizer and dropbox import alike).
/// </summary>
/// <param name="store">Storage of the rules and the collision strategy.</param>
/// <param name="editorLauncher">Opens the rule set editor dialog.</param>
public sealed partial class NamingRulesVm(IOrganizerRulesStore store, IRuleSetEditorLauncher editorLauncher) : ObservableObject {
    // Overwrite is deliberately not offered: it would replace another book's file and leave two
    // records on one path, so the host treats a stored Overwrite exactly like Skip.
    private static readonly IReadOnlyList<CollisionStrategy> _availableCollisionStrategies =
        [CollisionStrategy.Skip, CollisionStrategy.AutoSuffix];

    private bool _isLoading;

    public RuleSetListVm RuleSetList { get; } = new(store, editorLauncher);
    public IReadOnlyList<CollisionStrategy> AvailableCollisionStrategies => _availableCollisionStrategies;

    [ObservableProperty] private CollisionStrategy _collisionStrategy = CollisionStrategy.Skip;

    public async Task LoadAsync(CancellationToken ct = default) {
        _isLoading = true;
        try {
            await RuleSetList.LoadAsync(ct);

            var stored = (await store.GetAsync(ct)).CollisionStrategy;
            CollisionStrategy = stored is CollisionStrategy.Overwrite ? CollisionStrategy.Skip : stored;
        } finally {
            _isLoading = false;
        }
    }

    partial void OnCollisionStrategyChanged(CollisionStrategy value) {
        if (!_isLoading) _ = store.SetCollisionStrategyAsync(value);
    }
}
