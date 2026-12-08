// src/UI/Controls/AuthorDeleteDialog.xaml.cs
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Folio.Contracts.DTOs;

namespace Folio.UI.Controls;

/// <summary>One selectable risky co-author row. Plain mutable class — CheckBox TwoWay
/// binding only needs to push the user's choice into IsSelected, no change notification required.</summary>
public sealed class RiskyCoAuthorItem(long authorId, string label) {
    public long AuthorId { get; } = authorId;
    public string Label { get; } = label;
    public bool IsSelected { get; set; }
}

/// <summary>Result of a confirmed author-deletion dialog.</summary>
public sealed record AuthorDeletionChoice(IReadOnlyList<long> SelectedRiskyAuthorIds);

public partial class AuthorDeleteDialog {
    private static readonly BitmapImage DangerIcon =
        new(new Uri("pack://application:,,,/Assets/Icons/danger.png", UriKind.Absolute));

    private readonly List<RiskyCoAuthorItem> _riskyItems;

    private AuthorDeleteDialog(
        string authorName, int soleAuthoredCount, bool deleteFiles,
        IReadOnlyList<CoAuthorImpactDto> safeCoAuthors,
        IReadOnlyList<CoAuthorImpactDto> riskyCoAuthors) {
        InitializeComponent();

        IconImage.Source = DangerIcon;
        ConfirmButton.Background = new SolidColorBrush(Color.FromRgb(0xD3, 0x2F, 0x2F));

        TitleText.Text = "Delete Author";
        MessageText.Text = BuildMessage(authorName, soleAuthoredCount, safeCoAuthors.Count, deleteFiles);

        if (safeCoAuthors.Count > 0)
            SafeList.ItemsSource = safeCoAuthors.Select(c => $"{c.Name} — {c.SharedBookCount} book(s)").ToList();
        else
            SafePanel.Visibility = Visibility.Collapsed;

        _riskyItems = riskyCoAuthors
            .Select(c => new RiskyCoAuthorItem(
                c.AuthorId,
                $"{c.Name} — {c.SharedBookCount} shared, {c.TotalBookCount} total book(s)"))
            .ToList();

        if (_riskyItems.Count > 0)
            RiskyList.ItemsSource = _riskyItems;
        else
            RiskyPanel.Visibility = Visibility.Collapsed;
    }

    private static string BuildMessage(string authorName, int soleAuthoredCount, int safeCount, bool deleteFiles) {
        var bookWarning = soleAuthoredCount switch {
            0 => "This author has no books of their own.",
            1 => "1 book belonging solely to this author will be deleted.",
            _ => $"{soleAuthoredCount} books belonging solely to this author will be deleted."
        };

        var clusterWarning = safeCount > 0
            ? $" {safeCount} co-author(s) with no other books will be removed as well."
            : string.Empty;

        var fileWarning = deleteFiles ? " Files will also be removed from disk." : string.Empty;

        return $"Delete author \"{authorName}\"?\n\n{bookWarning}{clusterWarning}{fileWarning}\n\nThis cannot be undone.";
    }

    private void Confirm_Click(object sender, RoutedEventArgs e) { DialogResult = true; Close(); }
    private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }

    private void DragArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e) {
        if (e.Key == Key.Escape) { DialogResult = false; Close(); }
    }

    /// <summary>Shows the dialog. Returns null if cancelled, otherwise the user's risky-author selection.</summary>
    public static AuthorDeletionChoice? Show(
        Window owner, string authorName, int soleAuthoredCount, bool deleteFiles,
        IReadOnlyList<CoAuthorImpactDto> safeCoAuthors,
        IReadOnlyList<CoAuthorImpactDto> riskyCoAuthors) {
        var dialog = new AuthorDeleteDialog(authorName, soleAuthoredCount, deleteFiles, safeCoAuthors, riskyCoAuthors) {
            Owner = owner
        };

        if (dialog.ShowDialog() != true) return null;

        var selected = dialog._riskyItems.Where(i => i.IsSelected).Select(i => i.AuthorId).ToList();
        return new AuthorDeletionChoice(selected);
    }
}
