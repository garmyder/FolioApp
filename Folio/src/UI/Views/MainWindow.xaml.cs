// src/UI/Views/MainWindow.xaml.cs

using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Folio.UI.Behaviors;
using Folio.UI.Controls;
using Folio.UI.ViewModels;

namespace Folio.UI.Views;

public partial class MainWindow {
    private AuthorListItemVm? _authorDragSource;
    private Point _authorDragStartPoint;
    private readonly List<MenuItem> _pluginMenuItems = [];
    private readonly Func<AboutWindow> _createAboutWindow;

    public MainWindow(MainWindowVm vm, ColumnWidthSyncCoordinator coordinator, Func<AboutWindow> createAboutWindow) {
        _createAboutWindow = createAboutWindow;
        InitializeComponent();
        DataContext = vm;

        ApplySavedLayout(vm);
        BuildPluginMainMenuItems(vm);
        vm.PluginMainMenuChanged += () => Dispatcher.InvokeAsync(() => BuildPluginMainMenuItems(vm));


        BuildRecentLibrariesMenuItems(vm);
        BuildDeleteLibraryMenuItems(vm);
        BuildAuthorRatingMenuItems(vm);
        vm.RecentLibraries.CollectionChanged += (_, _) => {
            BuildRecentLibrariesMenuItems(vm);
            BuildDeleteLibraryMenuItems(vm);
        };

        coordinator.Register(AuthorBooksGrid,      () => vm.WindowLayout.BookColumns);
        coordinator.Register(BookFiltersGrid,         () => vm.WindowLayout.BookColumns);
        coordinator.Register(CollectionsTabGrid,   () => vm.WindowLayout.BookColumns);

        Loaded  += async (_, _) => await vm.LoadAuthorsCommand.ExecuteAsync(null);

        // Persist only user-defined widths; an unrendered grid reports MinWidth, not a real width.
        Closing += (_, _) => vm.CaptureWindowGeometry(Left, Top, Width, Height,
            WindowState == WindowState.Maximized,
            coordinator.Resolve(vm.WindowLayout.BookColumns));
    }

    /// <summary>Restores the previously saved window position, size, and maximized state.</summary>
    private void ApplySavedLayout(MainWindowVm vm) {
        var layout = vm.WindowLayout;
        Left = layout.Left;
        Top = layout.Top;
        Width = layout.Width;
        Height = layout.Height;
        if (layout.IsMaximized) WindowState = WindowState.Maximized;
    }

    /// <summary>
    /// Rebuilds the dynamic part of the "Open" submenu from vm.RecentLibraries. Re-run whenever
    /// the collection changes (after every successful library switch).
    /// </summary>
    private void BuildRecentLibrariesMenuItems(MainWindowVm vm) {
        OpenLibraryMenuItem.Items.Clear();

        if (vm.RecentLibraries.Count == 0) return;

        foreach (var recent in vm.RecentLibraries) {
            var captured = recent;
            var item = new MenuItem { Header = captured.DisplayName, ToolTip = captured.Path };
            item.Click += async (_, _) => await vm.OpenRecentLibraryCommand.ExecuteAsync(captured.Path);
            OpenLibraryMenuItem.Items.Add(item);
        }
    }

    /// <summary>
    /// Rebuilds the "Delete" submenu from vm.RecentLibraries. Unlike the "Open" submenu, there's
    /// no static leading item (deleting an arbitrary browsed file isn't offered — only libraries
    /// the app already knows about) and no separator: the list either fully occupies the submenu
    /// or a single disabled placeholder explains why it's empty.
    /// </summary>
    private void BuildDeleteLibraryMenuItems(MainWindowVm vm) {
        DeleteLibraryMenuItem.Items.Clear();

        if (vm.RecentLibraries.Count == 0) {
            DeleteLibraryMenuItem.Items.Add(new MenuItem { Header = "(no other libraries)", IsEnabled = false });
            return;
        }

        foreach (var recent in vm.RecentLibraries) {
            var captured = recent;
            var item = new MenuItem { Header = captured.DisplayName, ToolTip = captured.Path };
            item.Click += async (_, _) => await vm.DeleteRecentLibraryCommand.ExecuteAsync(captured.Path);
            DeleteLibraryMenuItem.Items.Add(item);
        }
    }

    /// <summary>
    /// Fills the "Rating" submenu of the authors context menu from <see cref="RatingPresentations.Author"/>.
    /// </summary>
    private void BuildAuthorRatingMenuItems(MainWindowVm vm) =>
        RatingMenuBuilder.Populate(AuthorRatingMenuItem, RatingPresentations.Author,
            (item, entry) => item.Click += (_, _) => vm.SetSelectedAuthorRatingCommand.Execute(entry.Rating));

    /// <summary>
    /// Rebuilds the plugin-contributed entries of the _Plugins menu. Runs at window construction and
    /// whenever a plugin registers or removes its entries (a library-switch reset), so a stale entry never
    /// keeps an unloaded plugin's closure alive or invokes its old code.
    /// </summary>
    private void BuildPluginMainMenuItems(MainWindowVm vm) {
        // Drop the previous generation so its click handlers (and the plugin closures they hold) become unreachable.
        foreach (var stale in _pluginMenuItems)
            PluginsMenuItem.Items.Remove(stale);
        _pluginMenuItems.Clear();

        foreach (var descriptor in vm.PluginMainMenuItems) {
            var captured = descriptor;
            var item = new MenuItem { Header = captured.Header };

            // Library-dependent entries follow the library state: disabled until a library is active.
            if (captured.RequiresLibrary)
                item.SetBinding(IsEnabledProperty, new Binding(nameof(MainWindowVm.HasLibrary)) { Source = vm });

            // Parent/group descriptors (Children set) have no direct action; only leaf descriptors are expected today.
            if (captured.OnClick is { } onClick)
                item.Click += async (_, _) => await onClick(null);

            PluginsMenuItem.Items.Add(item);
            _pluginMenuItems.Add(item);
        }
    }

    /// <summary>Forwards a click on a column header of the authors list to the sort command.</summary>
    private void AuthorsListView_ColumnHeaderClick(object sender, RoutedEventArgs e) {
        if (e.OriginalSource is GridViewColumnHeader { Column: { } column }
            && GridViewColumnSort.GetKey(column) is { } key
            && DataContext is MainWindowVm vm)
            vm.SortAuthorsCommand.Execute(key);
    }

    private void MenuItem_Exit_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>Opens the About window modally over the main window.</summary>
    private void MenuItem_About_Click(object sender, RoutedEventArgs e) {
        var window = _createAboutWindow();
        window.Owner = this;
        window.ShowDialog();
    }

    /// <summary>
    /// Forwards the TreeView selection to the ViewModel.
    /// The TreeView's built-in selection is used only as a trigger;
    /// actual state lives in <see cref="FiltersTabVm.SelectedGenre"/>.
    /// </summary>
    private void GenreTreeView_SelectedItemChanged(
        object sender, RoutedPropertyChangedEventArgs<object> e) {
        if (DataContext is MainWindowVm mainVm)
            mainVm.FiltersTab.SelectedGenre = e.NewValue as GenreNodeVm;
    }

    // ── Author merge via drag-and-drop ────────────────────────────────────
    // Dragging one author onto another merges the source into the target:
    // the source's books move to the target and the source author is removed.
    // See MainWindowVm.MergeAuthorsCommand.

    private void AuthorsListView_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
        _authorDragStartPoint = e.GetPosition(null);
    }

    private void AuthorsListView_PreviewMouseMove(object sender, MouseEventArgs e) {
        if (e.LeftButton != MouseButtonState.Pressed) return;

        var dragVector = _authorDragStartPoint - e.GetPosition(null);
        if (Math.Abs(dragVector.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(dragVector.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        if (FindAncestor<ListViewItem>(e.OriginalSource as DependencyObject)
            is not { DataContext: AuthorListItemVm author } item)
            return;

        _authorDragSource = author;
        DragDrop.DoDragDrop(item, author, DragDropEffects.Move);
    }

    private void AuthorsListView_Drop(object sender, DragEventArgs e) {
        var source = _authorDragSource;
        _authorDragSource = null;
        if (source is null) return;

        if (FindAncestor<ListViewItem>(e.OriginalSource as DependencyObject)
            is not { DataContext: AuthorListItemVm target })
            return;

        if (target.AuthorId == source.AuthorId) return; // dropped onto itself

        if (DataContext is MainWindowVm vm)
            vm.MergeAuthorsCommand.Execute((source, target));
    }

    /// <summary>Walks up the visual tree to find the nearest ancestor of type <typeparamref name="T"/>.</summary>
    private static T? FindAncestor<T>(DependencyObject? start) where T : DependencyObject {
        var current = start;
        while (current is not null) {
            if (current is T match) return match;
            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
