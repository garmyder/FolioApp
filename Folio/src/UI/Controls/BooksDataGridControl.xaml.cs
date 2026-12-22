// src/UI/Views/Controls/BooksDataGridControl.xaml.cs

using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Folio.Core.Settings;
using Folio.PluginApi;
using Folio.UI.ViewModels;
using Folio.UI.Views;

namespace Folio.UI.Controls;

/// <summary>
/// Code-behind for <see cref="BooksDataGridControl"/>.
/// Handles DataGrid interaction quirks that cannot be expressed in XAML bindings.
/// </summary>
public partial class BooksDataGridControl : IColumnWidthSyncTarget {
    private bool _isApplyingColumnWidths;
    private BooksListVm? _currentVm;
    private int _applyVersion;
    private bool _wasVerticalScrollBarVisible;

    public BooksDataGridControl() {
        InitializeComponent();
        SubscribeToColumnWidthChanges();
        DataContextChanged += OnDataContextChanged;

        // The space left for the Collections column changes on window resize
        // and when the vertical scrollbar is shown or hidden (e.g. switching authors).
        BooksDataGrid.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(OnScrollChanged));
    }

    // ── IColumnWidthSyncTarget ───────────────────────────────────────────

    /// <inheritdoc/>
    public event Action? FirstDataLoaded;

    /// <inheritdoc/>
    public event EventHandler<BookColumnWidths>? ColumnWidthsChanged;

    /// <inheritdoc/>
    public void ApplyColumnWidths(BookColumnWidths widths, bool deferred = false) {
        if (widths is { Title: <= 0, Genres: <= 0, Collections: <= 0 })
            return;

        var version = ++_applyVersion;

        if (!deferred) {
            // A direct apply makes any pending deferred one obsolete, so the grid must be shown.
            ApplyColumnWidthsCore(widths);
            BooksDataGrid.Opacity = 1;
            return;
        }

        BooksDataGrid.Opacity = 0;
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => {
            // A stale callback does nothing; the newer apply owns the opacity.
            if (version != _applyVersion)
                return;

            ApplyColumnWidthsCore(widths);
            BooksDataGrid.Opacity = 1;
        });
    }

    private void ApplyColumnWidthsCore(BookColumnWidths widths) {
        _isApplyingColumnWidths = true;
        try {
            if (widths.Title > 0)
                ColTitle.Width = new DataGridLength(widths.Title, DataGridLengthUnitType.Pixel);

            if (widths.Genres > 0)
                ColGenres.Width = new DataGridLength(widths.Genres, DataGridLengthUnitType.Pixel);

            ResetCollectionsStarWidth();
        } finally {
            _isApplyingColumnWidths = false;
        }
    }

    /// <summary>
    /// Returns the user-defined (pixel) column widths for persistence and synchronization.
    /// A column that is not pixel-sized has no user-defined width and is reported as 0.
    /// </summary>
    private BookColumnWidths GetColumnWidths() => new() {
        Title = FixedWidth(ColTitle),
        Genres = FixedWidth(ColGenres),
        Collections = 0 // star column - not persisted
    };

    private static double FixedWidth(DataGridColumn column) =>
        column.Width.IsAbsolute ? Math.Round(column.ActualWidth) : 0;

    // ── Column width change tracking ─────────────────────────────────────

    private void SubscribeToColumnWidthChanges() {
        var descriptor = DependencyPropertyDescriptor.FromProperty(
            DataGridColumn.WidthProperty,
            typeof(DataGridColumn));

        // The star column is not persisted and changes on every layout pass, so it is not tracked.
        descriptor.AddValueChanged(ColTitle, OnColumnWidthChanged);
        descriptor.AddValueChanged(ColGenres, OnColumnWidthChanged);
    }

    private void OnColumnWidthChanged(object? sender, EventArgs e) {
        if (_isApplyingColumnWidths) return;

        // An unrendered grid reports ActualWidth == MinWidth, so only a rendered grid can be trusted.
        if (!IsLoaded || !BooksDataGrid.IsVisible) return;

        // Auto/Star widths are rewritten by layout; a user resize always produces a pixel width.
        if (sender is not DataGridColumn { Width.IsAbsolute: true }) return;

        ColumnWidthsChanged?.Invoke(this, GetColumnWidths());
    }

    private void OnScrollChanged(object sender, ScrollChangedEventArgs e) {
        // Only the DataGrid's own ScrollViewer matters, not scrollers inside cell templates.
        if (e.OriginalSource is not ScrollViewer scrollViewer
            || !ReferenceEquals(scrollViewer.TemplatedParent, BooksDataGrid))
            return;

        var isVisible = scrollViewer.ComputedVerticalScrollBarVisibility == Visibility.Visible;
        var disappeared = _wasVerticalScrollBarVisible && !isVisible;
        _wasVerticalScrollBarVisible = isVisible;

        // WPF does not hand the freed width back to a star column when the vertical scrollbar disappears.
        if (disappeared)
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, ResetCollectionsStarWidth);
    }

    private void ResetCollectionsStarWidth() =>
        ColCollections.Width = new DataGridLength(1, DataGridLengthUnitType.Star);

    // ── VM wiring via DataContextChanged ────────────────────────────────

    /// <summary>
    /// Tracks the current VM to wire/unwire <see cref="BooksListVm.FirstBooksLoaded"/>,
    /// which in turn raises <see cref="FirstDataLoaded"/> consumed by
    /// <see cref="ColumnWidthSyncCoordinator"/>.
    /// </summary>
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e) {
        if (_currentVm is not null) {
            _currentVm.FirstBooksLoaded -= OnFirstBooksLoaded;
            _currentVm.RowsRefreshed -= OnRowsRefreshed;
        }

        _currentVm = e.NewValue as BooksListVm;

        if (_currentVm is not null) {
            _currentVm.FirstBooksLoaded += OnFirstBooksLoaded;
            _currentVm.RowsRefreshed += OnRowsRefreshed;
        }
    }

    private void OnRowsRefreshed() {
        if (DataContext is not BooksListVm vm || vm.SelectedBook is null)
            return;

        // 1. Scroll the DataGrid to the selected element
        BooksDataGrid.ScrollIntoView(vm.SelectedBook);

        // 2. Use Dispatcher with priority Input to wait for completion
        // update the layout and close the modal windows
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => {
            // Return the keyboard focus to the DataGrid
            BooksDataGrid.Focus();

            if (BooksDataGrid.SelectedItem == null || BooksDataGrid.Columns.Count <= 0) return;

            // Set the active cell for the first column of the currently selected element
            BooksDataGrid.CurrentCell = new DataGridCellInfo(
                BooksDataGrid.SelectedItem,
                BooksDataGrid.Columns[0]
            );

            // Get the row container and focus directly on it
            if (BooksDataGrid.ItemContainerGenerator.ContainerFromItem(BooksDataGrid.SelectedItem) is not DataGridRow row) return;
            row.Focus();
            Keyboard.Focus(row);
        });
    }

    private void OnFirstBooksLoaded() => FirstDataLoaded?.Invoke();

    // ── Dependency Property ──────────────────────────────────────────────

    /// <summary>
    /// The ViewModel that drives this control.
    /// Set by the parent view; the DataGrid binds to it via DataContext.
    /// </summary>
    public static readonly DependencyProperty ViewModelProperty =
        DependencyProperty.Register(
            nameof(ViewModel),
            typeof(BooksListVm),
            typeof(BooksDataGridControl),
            new PropertyMetadata(null, OnViewModelChanged));

    public BooksListVm? ViewModel {
        get => (BooksListVm?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    private static void OnViewModelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) {
        if (d is BooksDataGridControl control)
            control.DataContext = e.NewValue;
    }

    // ── Context menu ─────────────────────────────────────────────────────

    /// <summary>
    /// Builds and opens the row context menu programmatically,
    /// giving direct access to <see cref="BooksListVm"/> commands
    /// without RelativeSource binding hacks.
    /// </summary>
    private void DataGridRow_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e) {
        if (sender is not DataGridRow row) return;
        if (BooksDataGrid.DataContext is not BooksListVm vm) return;

        row.IsSelected = true;

        var rowBook = row.DataContext as BookDetailsVm;

        // If any books are checked, commands should act on the whole checked set —
        // pass null so BooksListVm.ResolveTargets falls back to checkbox-selected books.
        // Only when nothing is checked does the row under the cursor become the target.
        var book = vm.HasCheckedBooks ? null : rowBook;

        var menu = BuildRowContextMenu(vm, book);
        menu.PlacementTarget = row;

        // Recycled DataGridRow containers persist for the DataGrid's lifetime; leaving the
        // built menu attached to row.ContextMenu would keep every plugin-contributed
        // MenuItem's Click closure (and the plugin instance it captures) alive indefinitely —
        // exactly what was blocking plugin AssemblyLoadContexts from ever unloading. Clearing
        // it on Closed is safe since a fresh menu is built from scratch on every right-click.
        menu.Closed += (_, _) => row.ContextMenu = null;

        row.ContextMenu = menu;
        row.ContextMenu.IsOpen = true;
        e.Handled = true;
    }

    /// <summary>
    /// Constructs the row context menu bound directly to <paramref name="vm"/>.
    /// Avoids RelativeSource binding issues with ContextMenu being outside the visual tree.
    /// </summary>
    private static ContextMenu BuildRowContextMenu(BooksListVm vm, BookDetailsVm? book) {
        var menu = new ContextMenu();

        // ── Rating submenu ───────────────────────────────────────────────
        var ratingItem = new MenuItem { Header = "Rating" };
        RatingMenuBuilder.Populate(ratingItem, RatingPresentations.Book, (item, entry) => {
            if (entry.Rating is { } rating) {
                item.Command = vm.SetRateFromStringCommand;
                item.CommandParameter = rating.ToString(); // The enum name; parsed by SetRateFromString
            }
            else {
                item.Command = vm.ClearRateCommand;
            }
        });

        menu.Items.Add(ratingItem);

        // ── Toggle Read/Unread ───────────────────────────────────────────
        menu.Items.Add(new MenuItem {
            Header = "Toggle Read/Unread",
            Command = vm.ToggleReadCommand,
            CommandParameter = book
        });

        // ── Collections submenu ──────────────────────────────────────────
        // On the Collections tab grid (ActiveCollectionId set) the submenu only
        // offers removing books from the collection currently being viewed.
        // On Authors/Books tabs (ActiveCollectionId null) it offers adding books
        // to any collection, same as before.
        menu.Items.Add(BuildCollectionsSubmenu(vm, book));

        menu.Items.Add(new Separator());

        // ── Delete submenu ───────────────────────────────────────────────
        var deleteItem = new MenuItem { Header = "Delete" };

        deleteItem.Items.Add(new MenuItem {
            Header = "Book",
            Command = vm.DeleteSelectedCommand,
            CommandParameter = book
        });

        deleteItem.Items.Add(new MenuItem {
            Header = "Book + zip",
            Command = vm.DeleteSelectedWithFilesCommand,
            CommandParameter = book
        });

        menu.Items.Add(deleteItem);

        // ── Plugin-contributed items ───────────────────────────────────────
        if (vm.PluginBookMenuItems.Count > 0) {
            menu.Items.Add(new Separator());
            foreach (var descriptor in vm.PluginBookMenuItems)
                menu.Items.Add(BuildPluginMenuItem(descriptor, vm, book));
        }

        return menu;
    }

    /// <summary>
    /// Builds the "Collections..." submenu.
    /// On Authors/Books tabs (<see cref="BooksListVm.ActiveCollectionId"/> is null): lists every
    /// collection lazily, loaded when the submenu opens, so browsing the top-level context menu
    /// never triggers a query. Clicking a collection adds the resolved target books to it.
    /// On the Collections tab (ActiveCollectionId set): offers a single "Delete book(s)" entry
    /// that removes the resolved target books from the collection currently being viewed.
    /// </summary>
    private static MenuItem BuildCollectionsSubmenu(BooksListVm vm, BookDetailsVm? book) {
        var collectionsItem = new MenuItem { Header = "Collections" };

        if (vm.ActiveCollectionId is { } activeCollectionId) {
            var deleteBooksItem = new MenuItem { Header = "Remove book(s)" };
            deleteBooksItem.Click += async (_, _) => await vm.RemoveFromCollectionAsync(book, activeCollectionId);
            collectionsItem.Items.Add(deleteBooksItem);
            return collectionsItem;
        }

        // Placeholder so the submenu arrow shows up before the real items are loaded.
        collectionsItem.Items.Add(new MenuItem { Header = "Loading...", IsEnabled = false });

        var loaded = false;

        collectionsItem.SubmenuOpened += async (_, _) => {
            if (loaded) return;
            loaded = true;

            var items = await vm.GetCollectionMenuItemsAsync(book);

            collectionsItem.Items.Clear();
            collectionsItem.Items.Add(new MenuItem {
                Header = "New...",
                Command = vm.CreateCollectionFromBookCommand,
                CommandParameter = book
            });

            if (items.Count > 0)
                collectionsItem.Items.Add(new Separator());

            foreach (var dto in items) {
                var collectionId = dto.CollectionId;
                var menuEntry = new MenuItem { Header = dto.Name };
                menuEntry.Click += async (_, _) => {
                    await vm.AddToCollectionAsync(book, collectionId, dto.Name);
                    loaded = false; // force a refresh next time the submenu opens
                };
                collectionsItem.Items.Add(menuEntry);
            }
        };

        return collectionsItem;
    }

    /// <summary>
    /// Recursively builds a WPF MenuItem from a plugin-contributed descriptor.
    /// A descriptor with Children becomes a submenu header (no click handler of its own);
    /// a leaf descriptor invokes the plugin action through the ViewModel.
    /// </summary>
    private static MenuItem BuildPluginMenuItem(MenuItemDescriptor descriptor, BooksListVm vm, BookDetailsVm? book) {
        var item = new MenuItem { Header = descriptor.Header };

        if (descriptor.Children is { Count: > 0 }) {
            foreach (var child in descriptor.Children)
                item.Items.Add(BuildPluginMenuItem(child, vm, book));
        } else {
            item.Click += async (_, _) => await vm.InvokePluginBookActionAsync(descriptor, book);
        }

        return item;
    }

    // ── Context menu opening: suppress on empty area ─────────────────────

    /// <summary>
    /// Cancels the context menu when right-clicking on an empty area
    /// (no row under the cursor).
    /// </summary>
    private void BooksDataGrid_ContextMenuOpening(object sender, ContextMenuEventArgs e) {
        if (sender is DataGrid grid &&
            grid.InputHitTest(Mouse.GetPosition(grid)) is DependencyObject hit &&
            ItemsControl.ContainerFromElement(grid, hit) is not DataGridRow)
            e.Handled = true;
    }

    // ── Opening a book ───────────────────────────────────────────────────

    /// <summary>Opens the row under the cursor; a double-click on the checkbox only toggles it.</summary>
    private void DataGridRow_MouseDoubleClick(object sender, MouseButtonEventArgs e) {
        if (sender is not DataGridRow { DataContext: BookDetailsVm book } row) return;
        if (BooksDataGrid.DataContext is not BooksListVm vm) return;
        if (e.OriginalSource is DependencyObject source && IsWithin<CheckBox>(source, row)) return;

        vm.OpenBookCommand.Execute(book);
        e.Handled = true;
    }

    /// <summary>Enter opens the selected book instead of moving the selection down.</summary>
    private void BooksDataGrid_PreviewKeyDown(object sender, KeyEventArgs e) {
        if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None) return;
        if (BooksDataGrid.DataContext is not BooksListVm { SelectedBook: { } book } vm) return;

        vm.OpenBookCommand.Execute(book);
        e.Handled = true;
    }

    // ── Book file link ───────────────────────────────────────────────────

    /// <summary>
    /// Shows the file in Explorer on a plain click; a drag selection or a scrollbar click is left alone.
    /// </summary>
    private void FilePath_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e) {
        if (sender is not TextBox { SelectionLength: 0, DataContext: BookFileVm file } textBox) return;
        if (e.OriginalSource is DependencyObject source && IsWithin<ScrollBar>(source, textBox)) return;

        file.ShowInExplorerCommand.Execute(null);
    }

    // Walks up from the clicked element to the row; non-visual elements (e.g. text runs) are crossed via the logical tree.
    private static bool IsWithin<T>(DependencyObject node, DependencyObject boundary) where T : DependencyObject {
        for (DependencyObject? current = node; current is not null && current != boundary; current = ParentOf(current))
            if (current is T)
                return true;

        return false;
    }

    private static DependencyObject? ParentOf(DependencyObject node) =>
        node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
}
