// Folio.Plugins.Reader/ReaderWindow.xaml.cs

using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;
using Folio.PluginApi;
using Folio.Formats.Abstractions.Content;
using Folio.Plugins.Reader.Rendering;

namespace Folio.Plugins.Reader;

public partial class ReaderWindow {
    private const int WheelThrottleMs = 180;
    private const int PopupReopenGuardMs = 250;
    private const int SaveDebounceMs = 500;
    private const double MinVisibleWidth = 100;
    private const double MinVisibleHeight = 50;

    private static readonly DependencyProperty[] PagingProperties = [
        DocumentViewerBase.MasterPageNumberProperty,
        DocumentViewerBase.PageCountProperty,
        DocumentViewerBase.CanGoToNextPageProperty,
        DocumentViewerBase.CanGoToPreviousPageProperty
    ];

    private readonly ReaderSettings _settings;
    private readonly AppearanceVm _appearance;
    private readonly DispatcherTimer _saveTimer;
    private readonly Dictionary<Popup, DateTime> _popupClosedAt = [];

    private ReaderVm? _vm;
    private FlowDocumentBuilder? _builder;
    private long _lastWheelTick;
    private DynamicDocumentPaginator? _paginator;
    private double? _pendingJump;
    private bool _idleRefreshQueued;

    // Pagination is complete when the page count of the shown document is final.
    private bool IsPaginationComplete => _paginator?.IsPageCountValid == true;

    /// <summary>Raised (debounced) with a snapshot of the settings whenever appearance or placement changes.</summary>
    public event Action<ReaderSettings>? SettingsChanged;

    public ReaderWindow(ReaderSettings settings) {
        _settings = settings.Clone();
        _appearance = new AppearanceVm(_settings);
        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(SaveDebounceMs) };
        _saveTimer.Tick += (_, _) => PublishSettings();

        InitializeComponent();
        ApplyTheme();
        SubscribePaging();
        _appearance.Changed += OnAppearanceChanged;

        // The window has no maximize button, so a maximized state (e.g. via Win+Up) is reverted.
        StateChanged += (_, _) => {
            if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal;
        };
        LocationChanged += (_, _) => ScheduleSave();
        SizeChanged += (_, _) => ScheduleSave();
        // Page counts depend on the page size, so a resize invalidates every measurement.
        PageViewer.SizeChanged += (_, _) => {
            _vm?.InvalidateMeasurements();
            RefreshPagingWhenIdle();
        };

        if (!TryRestorePlacement())
            WindowCenteringHelper.CenterOverOwnerOnLoad(this);
    }

    /// <summary>Shows the book at the remembered position (or its first page), replacing the previously opened book.</summary>
    public void OpenBook(BookContent book) {
        _vm = new ReaderVm(book, _appearance);
        _builder = new FlowDocumentBuilder(book, _appearance.ToAppearance(), PageViewer);
        _builder.NoteClicked += OnNoteClicked;
        DataContext = _vm;

        var saved = _settings.FindPosition(_vm.BookKey);
        GoToChapter(saved?.Chapter ?? 0, Math.Clamp(saved?.Fraction ?? 0, 0d, 1d));
    }


    // ── Appearance and placement ─────────────────────────────────────────

    private void ApplyTheme() => ThemeResources.Apply(Resources, _appearance.Theme);

    private void OnAppearanceChanged() {
        ApplyTheme();
        ScheduleSave();

        if (_vm is null || _builder is null) return;

        // Pages are recalculated, so the reader returns to the same relative place in the chapter.
        _builder.UpdateAppearance(_appearance.ToAppearance());
        ShowChapter(_vm.ChapterIndex, CurrentChapterFraction());
    }

    private bool TryRestorePlacement() {
        if (_settings.WindowWidth is { } width && _settings.WindowHeight is { } height) {
            Width = Math.Max(MinWidth, width);
            Height = Math.Max(MinHeight, height);
        }

        if (_settings.WindowLeft is not { } left || _settings.WindowTop is not { } top) return false;
        if (!IsOnScreen(left, top, Width, Height)) return false;

        Left = left;
        Top = top;
        return true;
    }

    // A saved position is ignored when the monitor it was on is no longer connected.
    private static bool IsOnScreen(double left, double top, double width, double height) {
        var screen = new Rect(
            SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        var overlap = Rect.Intersect(new Rect(left, top, width, height), screen);

        return !overlap.IsEmpty && overlap.Width >= MinVisibleWidth && overlap.Height >= MinVisibleHeight;
    }

    private void ScheduleSave() {
        if (!IsLoaded) return;

        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void PublishSettings() {
        _saveTimer.Stop();
        _appearance.WriteTo(_settings);

        if (IsLoaded && WindowState == WindowState.Normal) {
            _settings.WindowLeft = Left;
            _settings.WindowTop = Top;
            _settings.WindowWidth = Width;
            _settings.WindowHeight = Height;
        }

        SettingsChanged?.Invoke(_settings.Clone());
    }

    // ── Chapter and page navigation ──────────────────────────────────────

    /// <summary>Shows a chapter and moves to the page at the given relative position (0 = first, 1 = last page).</summary>
    /// <summary>Shows a chapter and moves to the page at the given relative position (0 = first, 1 = last page).</summary>
    private void ShowChapter(int index, double startFraction) {
        if (_vm is null || _builder is null) return;

        NotePopup.IsOpen = false;
        DetachPaginator();

        _vm.ChapterIndex = index;
        _pendingJump = startFraction > 0 ? startFraction : null;

        var document = _builder.Build(_vm.Book.Chapters[index]);

        // Subscribed before the document is shown: a one-page chapter can finish its pagination immediately.
        if (document is IDocumentPaginatorSource { DocumentPaginator: DynamicDocumentPaginator paginator }) {
            _paginator = paginator;
            paginator.PaginationCompleted += OnPaginationCompleted;
        }

        // A new document always opens on its first page. When another page is requested, the viewer stays hidden
        // until pagination finishes and the jump is made, so the wrong page is never visible.
        PageViewer.Opacity = _paginator is not null && _pendingJump is not null ? 0 : 1;
        PageViewer.Document = document;

        UpdatePaging();
        RefreshPagingWhenIdle();
    }

    // Raised after the first pagination and after every re-pagination (window resize, new typography).
    private void OnPaginationCompleted(object? sender, EventArgs e) {
        if (!ReferenceEquals(sender, _paginator)) return;

        CompletePendingJump();
        UpdatePaging();
    }

    private void DetachPaginator() {
        if (_paginator is null) return;

        _paginator.PaginationCompleted -= OnPaginationCompleted;
        _paginator = null;
    }

    // Shown after the layout pass that applies the page jump, so the intermediate page is never rendered.
    private void RevealPage() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => { PageViewer.Opacity = 1; });

    private double CurrentChapterFraction() =>
        PageViewer.PageCount > 1 ? (PageViewer.MasterPageNumber - 1d) / (PageViewer.PageCount - 1) : 0d;

    // Performs the requested page jump as soon as the page count is final; safe to call repeatedly.
    private void CompletePendingJump() {
        if (_pendingJump is not { } fraction || !IsPaginationComplete) return;

        _pendingJump = null;

        if (PageViewer.PageCount > 1)
            PageViewer.GoToPage(1 + (int)Math.Round(fraction * (PageViewer.PageCount - 1)));

        RevealPage();
    }

    // When the dispatcher is idle, pagination has finished: this catches completions that were signalled too early
    // or not at all (one-page chapters, re-pagination after a resize).
    private void RefreshPagingWhenIdle() {
        if (_idleRefreshQueued) return;

        _idleRefreshQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => {
            _idleRefreshQueued = false;
            CompletePendingJump();
            UpdatePaging();
        });
    }

    private void GoNext() {
        if (_vm is null) return;

        if (PageViewer.CanGoToNextPage)
            PageViewer.NextPage();
        else if (IsPaginationComplete && _vm.ChapterIndex < _vm.LastChapterIndex)
            ShowChapter(_vm.ChapterIndex + 1, startFraction: 0);
    }

    private void GoPrevious() {
        if (_vm is null) return;

        if (PageViewer.CanGoToPreviousPage)
            PageViewer.PreviousPage();
        else if (IsPaginationComplete && _vm.ChapterIndex > 0)
            ShowChapter(_vm.ChapterIndex - 1, startFraction: 1);
    }

    private void GoToChapter(int index, double startFraction = 0) {
        if (_vm is null) return;
        ShowChapter(Math.Clamp(index, 0, _vm.LastChapterIndex), startFraction);
    }

    // ── Paging state ─────────────────────────────────────────────────────

    // The viewer exposes its paging state only through dependency properties, so changes are observed explicitly.
    private void SubscribePaging() {
        foreach (var property in PagingProperties)
            DependencyPropertyDescriptor.FromProperty(property, typeof(FlowDocumentPageViewer))
                ?.AddValueChanged(PageViewer, OnPagingChanged);
    }

    private void UnsubscribePaging() {
        foreach (var property in PagingProperties)
            DependencyPropertyDescriptor.FromProperty(property, typeof(FlowDocumentPageViewer))
                ?.RemoveValueChanged(PageViewer, OnPagingChanged);
    }

    private void OnPagingChanged(object? sender, EventArgs e) => UpdatePaging();

    // Position is recorded only when the page count is final and no jump is pending, so transient pages are never saved.
    private void UpdatePaging() {
        if (_vm is null) return;

        var final = IsPaginationComplete && _pendingJump is null;

        _vm.UpdatePaging(
            PageViewer.MasterPageNumber,
            PageViewer.PageCount,
            PageViewer.CanGoToNextPage,
            PageViewer.CanGoToPreviousPage,
            final);

        if (final && _settings.RememberPosition(_vm.BookKey, _vm.ChapterIndex, CurrentChapterFraction()))
            ScheduleSave();
    }

    // ── Input ────────────────────────────────────────────────────────────

    private bool IsAnyPopupOpen => TocPopup.IsOpen || FontPopup.IsOpen || NotePopup.IsOpen;

    private void OnPreviousClick(object sender, RoutedEventArgs e) => GoPrevious();

    private void OnNextClick(object sender, RoutedEventArgs e) => GoNext();

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnPreviewKeyDown(object sender, KeyEventArgs e) {
        if (IsAnyPopupOpen) {
            if (e.Key != Key.Escape) return;

            TocPopup.IsOpen = false;
            FontPopup.IsOpen = false;
            NotePopup.IsOpen = false;
            e.Handled = true;
            return;
        }

        var ctrl = Keyboard.Modifiers == ModifierKeys.Control;

        switch (e.Key) {
            case Key.OemPlus or Key.Add when ctrl:
                _appearance.IncreaseFontSizeCommand.Execute(null);
                break;
            case Key.OemMinus or Key.Subtract when ctrl:
                _appearance.DecreaseFontSizeCommand.Execute(null);
                break;
            case Key.Right or Key.PageDown or Key.Down or Key.Space:
                GoNext();
                break;
            case Key.Left or Key.PageUp or Key.Up:
                GoPrevious();
                break;
            case Key.Home:
                GoToChapter(0);
                break;
            case Key.End:
                GoToChapter(int.MaxValue, startFraction: 1);
                break;
            case Key.Escape:
                Close();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e) {
        if (IsAnyPopupOpen) return;

        e.Handled = true;

        // Ctrl+wheel changes the font size instead of turning pages.
        if (Keyboard.Modifiers == ModifierKeys.Control) {
            if (e.Delta > 0) _appearance.IncreaseFontSizeCommand.Execute(null);
            else _appearance.DecreaseFontSizeCommand.Execute(null);
            return;
        }

        // Touchpads emit bursts of wheel events; throttling keeps one gesture to one page.
        var now = Environment.TickCount64;
        if (now - _lastWheelTick < WheelThrottleMs) return;
        _lastWheelTick = now;

        if (e.Delta < 0) GoNext();
        else GoPrevious();
    }

    // ── Popups ───────────────────────────────────────────────────────────

    private void OnChaptersClick(object sender, RoutedEventArgs e) {
        if (_vm is null || JustClosed(TocPopup)) return;

        TocList.SelectedItem = _vm.FindCurrentTocItem();
        TocPopup.IsOpen = true;
    }

    private void OnFontClick(object sender, RoutedEventArgs e) {
        if (_vm is null || JustClosed(FontPopup)) return;

        FontPopup.IsOpen = true;
    }

    private void OnTocOpened(object? sender, EventArgs e) {
        if (TocList.SelectedItem is not { } selected) return;

        // The list is not measured yet when the popup opens, so scrolling is deferred.
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => TocList.ScrollIntoView(selected));
    }

    private void OnPopupClosed(object? sender, EventArgs e) {
        if (sender is Popup popup)
            _popupClosedAt[popup] = DateTime.UtcNow;
    }

    // A click that has just closed a popup (outside-click) must not reopen it: the button acts as a toggle.
    private bool JustClosed(Popup popup) =>
        _popupClosedAt.TryGetValue(popup, out var closedAt) &&
        (DateTime.UtcNow - closedAt).TotalMilliseconds < PopupReopenGuardMs;

    private void OnTocItemClick(object sender, MouseButtonEventArgs e) {
        if (sender is not ListBoxItem { DataContext: TocItem item }) return;

        TocPopup.IsOpen = false;
        GoToChapter(item.ChapterIndex);
    }

    // Reopening moves the popup to the current mouse position when another note is clicked.
    private void OnNoteClicked(string text) {
        NoteText.Text = text;
        NotePopup.IsOpen = false;
        NotePopup.IsOpen = true;
    }

    protected override void OnClosed(EventArgs e) {
        PublishSettings();

        _appearance.Changed -= OnAppearanceChanged;
        UnsubscribePaging();
        PageViewer.Document = null;
        base.OnClosed(e);
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
}
