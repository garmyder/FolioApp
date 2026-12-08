// Folio.Plugins.Reader/Rendering/FlowDocumentBuilder.cs

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using Folio.Formats.Abstractions.Content;

namespace Folio.Plugins.Reader.Rendering;

/// <summary>Converts a <see cref="Chapter"/> of the content model into a paginated WPF <see cref="FlowDocument"/>.</summary>
public sealed class FlowDocumentBuilder {
    // A column wider than any page keeps the viewer in single-column mode.
    private const double SingleColumnWidth = 100_000;

    private readonly BookContent _book;
    private ReaderAppearance _appearance;
    private readonly FrameworkElement _pageHost;
    private readonly XmlLanguage _language;
    private Brush _textBrush;
    private Brush _linkBrush;
    private readonly Dictionary<string, BitmapSource?> _images = new(StringComparer.Ordinal);

    /// <summary>Raised when the user clicks a footnote marker; carries the note text.</summary>
    public event Action<string>? NoteClicked;

    /// <param name="book">Book content.</param>
    /// <param name="appearance">Appearance.</param>
    /// <param name="pageHost">Element whose height limits the size of block images (the page viewer).</param>
    public FlowDocumentBuilder(BookContent book, ReaderAppearance appearance, FrameworkElement pageHost) {
        _book = book;
        _pageHost = pageHost;
        _language = ResolveLanguage(book.Language);
        UpdateAppearance(appearance);
    }

    /// <summary>Switches typography and colors; the decoded image cache is kept.</summary>
    [MemberNotNull(nameof(_appearance), nameof(_textBrush), nameof(_linkBrush))]
    public void UpdateAppearance(ReaderAppearance appearance) {
        _appearance = appearance;
        _textBrush = CreateBrush(appearance.TextColor);
        _linkBrush = CreateBrush(appearance.LinkColor);
    }

    private double FontSize => _appearance.FontSize;

    public FlowDocument Build(Chapter chapter) {
        var document = new FlowDocument {
            FontFamily = new FontFamily(_appearance.FontFamily),
            FontSize = FontSize,
            Foreground = _textBrush,
            Language = _language,
            LineHeight = FontSize * _appearance.LineHeightFactor,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            TextAlignment = TextAlignment.Justify,
            PagePadding = new Thickness(
                _appearance.HorizontalMargin, _appearance.TopMargin,
                _appearance.HorizontalMargin, _appearance.BottomMargin),
            ColumnWidth = SingleColumnWidth,
            IsOptimalParagraphEnabled = true,
            IsHyphenationEnabled = true
        };

        foreach (var block in chapter.Blocks) {
            if (ConvertBlock(block) is { } converted)
                document.Blocks.Add(converted);
        }

        return document;
    }

    // ── Blocks ───────────────────────────────────────────────────────────

    private Block? ConvertBlock(ContentBlock block) => block switch {
        ParagraphBlock p => BuildBodyParagraph(p),
        HeadingBlock h => BuildHeading(h),
        SubtitleBlock s => BuildSubtitle(s),
        TextAuthorBlock a => BuildTextAuthor(a),
        StanzaBlock st => BuildStanza(st),
        ImageBlock i => BuildImage(i),
        EmptyLineBlock => BuildEmptyLine(),
        QuoteBlock q => BuildQuote(q),
        _ => null
    };

    private Paragraph NewParagraph(IEnumerable<ContentInline> inlines) {
        var paragraph = new Paragraph { Margin = new Thickness(0), TextIndent = 0 };
        AppendInlines(paragraph.Inlines, inlines);
        return paragraph;
    }

    private Paragraph BuildBodyParagraph(ParagraphBlock block) {
        var paragraph = NewParagraph(block.Inlines);
        paragraph.TextIndent = FontSize * 1.5;
        return paragraph;
    }

    private Paragraph BuildHeading(HeadingBlock block) {
        var scale = block.Level switch { 1 => 1.6, 2 => 1.35, _ => 1.15 };

        var paragraph = NewParagraph(block.Inlines);
        paragraph.FontSize = FontSize * scale;
        paragraph.LineHeight = paragraph.FontSize * _appearance.LineHeightFactor;
        paragraph.FontWeight = FontWeights.SemiBold;
        paragraph.TextAlignment = TextAlignment.Center;
        paragraph.Margin = new Thickness(0, FontSize * 1.2, 0, FontSize * 0.9);
        paragraph.KeepWithNext = true;
        return paragraph;
    }

    private Paragraph BuildSubtitle(SubtitleBlock block) {
        var paragraph = NewParagraph(block.Inlines);
        paragraph.FontWeight = FontWeights.SemiBold;
        paragraph.TextAlignment = TextAlignment.Center;
        paragraph.Margin = new Thickness(0, FontSize * 0.6, 0, FontSize * 0.6);
        paragraph.KeepWithNext = true;
        return paragraph;
    }

    private Paragraph BuildTextAuthor(TextAuthorBlock block) {
        var paragraph = NewParagraph(block.Inlines);
        paragraph.FontStyle = FontStyles.Italic;
        paragraph.TextAlignment = TextAlignment.Right;
        paragraph.Margin = new Thickness(0, FontSize * 0.3, 0, FontSize * 0.6);
        return paragraph;
    }

    private Paragraph BuildStanza(StanzaBlock block) {
        var paragraph = new Paragraph {
            TextAlignment = TextAlignment.Left,
            TextIndent = 0,
            KeepTogether = true,
            Margin = new Thickness(FontSize * 2, 0, 0, FontSize * 0.7)
        };

        for (var i = 0; i < block.Lines.Count; i++) {
            if (i > 0) paragraph.Inlines.Add(new LineBreak());
            AppendInlines(paragraph.Inlines, block.Lines[i]);
        }

        return paragraph;
    }

    // An empty paragraph with a single space renders as exactly one blank line.
    private static Paragraph BuildEmptyLine() =>
        new(new Run(" ")) { Margin = new Thickness(0), TextIndent = 0 };

    private Section BuildQuote(QuoteBlock block) {
        var indent = block.Kind switch {
            QuoteKind.Epigraph => FontSize * 6,
            QuoteKind.Cite => FontSize * 2,
            _ => 0d
        };
        var rightIndent = block.Kind == QuoteKind.Cite ? FontSize * 2 : 0d;

        var section = new Section { Margin = new Thickness(indent, FontSize * 0.5, rightIndent, FontSize * 0.5) };
        if (block.Kind == QuoteKind.Epigraph) {
            section.FontStyle = FontStyles.Italic;
            section.TextAlignment = TextAlignment.Left;
        }

        foreach (var child in block.Blocks) {
            if (ConvertBlock(child) is { } converted)
                section.Blocks.Add(converted);
        }

        return section;
    }

    private Block? BuildImage(ImageBlock block) {
        var source = LoadImage(block.ResourceId);
        if (source is null) return null;

        var image = new Image {
            Source = source,
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.DownOnly,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        // A block image cannot be split between pages, so it must never be taller than one page.
        image.SetBinding(FrameworkElement.MaxHeightProperty, new Binding(nameof(FrameworkElement.ActualHeight)) {
            Source = _pageHost,
            Converter = PageHeightConverter.Instance,
            ConverterParameter = _appearance.TopMargin + _appearance.BottomMargin + 4
        });

        return new BlockUIContainer(image) { Margin = new Thickness(0, FontSize * 0.5, 0, FontSize * 0.5) };
    }

    // ── Inlines ──────────────────────────────────────────────────────────

    private void AppendInlines(InlineCollection target, IEnumerable<ContentInline> inlines) {
        foreach (var inline in inlines) {
            if (ConvertInline(inline) is { } converted)
                target.Add(converted);
        }
    }

    private Inline? ConvertInline(ContentInline inline) => inline switch {
        TextRun t => new Run(t.Text),
        StyledSpan s => BuildSpan(s),
        NoteReference n => BuildNote(n),
        LinkSpan l => BuildLink(l),
        InlineImage i => BuildInlineImage(i),
        LineBreakInline => new LineBreak(),
        _ => null
    };

    private Span BuildSpan(StyledSpan styled) {
        var span = new Span();

        if (styled.Style.HasFlag(InlineStyle.Emphasis)) span.FontStyle = FontStyles.Italic;
        if (styled.Style.HasFlag(InlineStyle.Strong)) span.FontWeight = FontWeights.Bold;
        if (styled.Style.HasFlag(InlineStyle.Strikethrough)) span.TextDecorations = TextDecorations.Strikethrough;
        if (styled.Style.HasFlag(InlineStyle.Code)) span.FontFamily = new FontFamily("Consolas");

        if (styled.Style.HasFlag(InlineStyle.Superscript)) {
            span.BaselineAlignment = BaselineAlignment.Superscript;
            span.FontSize = FontSize * 0.7;
        } else if (styled.Style.HasFlag(InlineStyle.Subscript)) {
            span.BaselineAlignment = BaselineAlignment.Subscript;
            span.FontSize = FontSize * 0.7;
        }

        AppendInlines(span.Inlines, styled.Children);
        return span;
    }

    // A footnote marker shows the note text as a tooltip.
    private Span BuildNote(NoteReference note) {
        var hasText = _book.Notes.TryGetValue(note.NoteId, out var text) && text.Length > 0;

        // Without text there is nothing to show, so the marker stays a plain superscript.
        Span marker = hasText ? new Hyperlink { TextDecorations = null, Cursor = Cursors.Hand } : new Span();
        marker.BaselineAlignment = BaselineAlignment.Superscript;
        marker.FontSize = FontSize * 0.9;
        marker.Foreground = _linkBrush;
        AppendInlines(marker.Inlines, note.Label);

        if (marker is Hyperlink link)
            link.Click += (_, _) => NoteClicked?.Invoke(text!);

        return marker;
    }

    private Span BuildLink(LinkSpan link) {
        var hyperlink = new Hyperlink { Foreground = _linkBrush };

        // Only web links are clickable; anything else is rendered as plain link-colored text.
        if (Uri.TryCreate(link.Href, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https") {
            hyperlink.NavigateUri = uri;
            hyperlink.RequestNavigate += OnRequestNavigate;
        }

        AppendInlines(hyperlink.Inlines, link.Children);
        return hyperlink;
    }

    private static void OnRequestNavigate(object sender, RequestNavigateEventArgs e) {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }

    private Inline? BuildInlineImage(InlineImage inline) {
        var source = LoadImage(inline.ResourceId);
        if (source is null) return null;

        var image = new Image {
            Source = source,
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.DownOnly,
            MaxHeight = FontSize * 2
        };

        return new InlineUIContainer(image) { BaselineAlignment = BaselineAlignment.Center };
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    // Decoded images are cached per book because the builder runs again for every chapter.
    private BitmapSource? LoadImage(string id) {
        if (_images.TryGetValue(id, out var cached)) return cached;

        BitmapSource? image = null;
        if (_book.Resources.GetResource(id) is { Length: > 0 } bytes) {
            try {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = new MemoryStream(bytes);
                bitmap.EndInit();
                bitmap.Freeze();
                image = bitmap;
            } catch (Exception ex) when (ex is NotSupportedException or FileFormatException or IOException or ArgumentException) {
                // Unsupported or corrupt image data: the image is skipped.
            }
        }

        _images[id] = image;
        return image;
    }

    private static XmlLanguage ResolveLanguage(string? language) {
        try {
            return XmlLanguage.GetLanguage(string.IsNullOrWhiteSpace(language) ? "en" : language);
        } catch (ArgumentException) {
            return XmlLanguage.GetLanguage("en");
        }
    }

    private static Brush CreateBrush(string hexColor) {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hexColor));
        brush.Freeze();
        return brush;
    }
}
