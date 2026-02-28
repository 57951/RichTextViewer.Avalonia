using global::Avalonia.Media;

namespace RichTextViewer.Avalonia.Rendering;

/// <summary>
/// Carries all visual and behavioural parameters used by <see cref="DocumentRenderer"/>
/// when converting a parsed document into an Avalonia control tree.
/// All properties are immutable after construction.
/// </summary>
public sealed record RenderOptions
{
  /// <summary>
  /// Gets a value indicating whether text should wrap at the container boundary.
  /// When <see langword="false"/>, lines scroll horizontally.
  /// </summary>
  public bool WordWrap { get; init; } = true;

  /// <summary>
  /// Gets the font family applied to every rendered line.
  /// </summary>
  public FontFamily FontFamily { get; init; } = FontFamily.Default;

  /// <summary>
  /// Gets the font size, in device-independent pixels, applied to every rendered line.
  /// </summary>
  public double FontSize { get; init; } = 14;

  /// <summary>
  /// Gets the fixed height, in device-independent pixels, used for blank-line spacer
  /// <c>TextBlock</c> elements.
  /// </summary>
  public double LineHeight { get; init; } = 22;

  /// <summary>
  /// Gets the default foreground brush applied to normal (non-quoted) lines.
  /// </summary>
  public IBrush ForegroundBrush { get; init; } = Brushes.Black;

  /// <summary>
  /// Gets the foreground and quote-bar brush for lines at quote depth 1
  /// (a single leading <c>&gt;</c> character).
  /// </summary>
  public IBrush QuoteDepth1Brush { get; init; } = Brushes.ForestGreen;

  /// <summary>
  /// Gets the foreground and quote-bar brush for lines at quote depth 2
  /// (two leading <c>&gt;</c> characters).
  /// </summary>
  public IBrush QuoteDepth2Brush { get; init; } = Brushes.SteelBlue;

  /// <summary>
  /// Gets the foreground and quote-bar brush for lines at quote depth 3
  /// (three or more leading <c>&gt;</c> characters).
  /// </summary>
  public IBrush QuoteDepth3Brush { get; init; } = Brushes.SlateGray;

  /// <summary>
  /// Gets the foreground brush applied to hyperlink spans.
  /// </summary>
  public IBrush HyperlinkBrush { get; init; } = Brushes.RoyalBlue;

  /// <summary>
  /// Gets the foreground brush applied to hyperlink spans where
  /// <see cref="IsUrlVisited"/> returns <see langword="true"/>.
  /// When <see langword="null"/>, visited links render using <see cref="HyperlinkBrush"/>.
  /// Both this property and <see cref="IsUrlVisited"/> must be non-<see langword="null"/> for
  /// visited colouring to take effect.
  /// </summary>
  public IBrush? VisitedHyperlinkBrush { get; init; } = null;

  /// <summary>
  /// Gets a delegate invoked at render time with the URL of each hyperlink span.
  /// Returns <see langword="true"/> if that URL has been visited.
  /// Visited-URL tracking is entirely the consuming application's responsibility;
  /// the library never stores, reads, or writes visited state.
  /// When <see langword="null"/>, all hyperlinks render using <see cref="HyperlinkBrush"/>.
  /// </summary>
  public Func<string, bool>? IsUrlVisited { get; init; } = null;

  /// <summary>
  /// Gets a value indicating whether hyperlink spans are underlined.
  /// When <see langword="false"/>, hyperlinks retain their brush colour and click
  /// behaviour but are rendered without an underline decoration.
  /// Defaults to <see langword="true"/>.
  /// </summary>
  public bool UnderlineHyperlinks { get; init; } = true;

  /// <summary>
  /// Gets the background brush applied to find-highlight runs.
  /// </summary>
  public IBrush HighlightBrush { get; init; } = Brushes.Yellow;

  /// <summary>
  /// Gets the foreground brush applied to find-highlight runs.
  /// </summary>
  public IBrush HighlightForegroundBrush { get; init; } = Brushes.Black;

  /// <summary>
  /// Gets the current find term. When non-<see langword="null"/> and non-empty,
  /// all case-insensitive occurrences are highlighted in rendered output.
  /// </summary>
  public string? FindTerm { get; init; }

  /// <summary>
  /// Gets the left indent margin, in device-independent pixels, applied to lines at quote
  /// depth 1 (a single leading <c>&gt;</c> character).
  /// </summary>
  public double QuoteDepth1Indent { get; init; } = 16;

  /// <summary>
  /// Gets the left indent margin, in device-independent pixels, applied to lines at quote
  /// depth 2 (two leading <c>&gt;</c> characters).
  /// </summary>
  public double QuoteDepth2Indent { get; init; } = 32;

  /// <summary>
  /// Gets the left indent margin, in device-independent pixels, applied to lines at quote
  /// depth 3 (three or more leading <c>&gt;</c> characters).
  /// </summary>
  public double QuoteDepth3Indent { get; init; } = 48;

  /// <summary>
  /// Gets an optional callback invoked when the user clicks a hyperlink, in place of the
  /// renderer's default browser-launch behaviour. The single argument is the resolved URL.
  /// When <see langword="null"/>, the renderer falls back to opening the URL via the system
  /// browser using <c>TopLevel.Launcher</c> or <c>Process.Start</c>.
  /// </summary>
  public Action<string>? HyperlinkClickedCallback { get; init; }

  /// <summary>
  /// Gets the font family used for <see cref="Model.SpanType.Code"/> inline spans
  /// and <see cref="Model.LineType.Preformatted"/> lines.
  /// Defaults to <see cref="FontFamily.Default"/> — consuming applications should
  /// set this to a monospace font appropriate for their target platform.
  /// </summary>
  public FontFamily MonospaceFontFamily { get; init; } = FontFamily.Default;

  /// <summary>
  /// Gets the background brush applied to inline <see cref="Model.SpanType.Code"/>
  /// spans. When <see langword="null"/>, no background tint is applied.
  /// </summary>
  public IBrush? CodeBackgroundBrush { get; init; } = null;

  /// <summary>
  /// Gets the URL schemes that are permitted to be launched when a hyperlink is clicked.
  /// Defaults to <c>http</c>, <c>https</c>, <c>ftp</c>, and <c>mailto</c>.
  /// </summary>
  /// <remarks>
  /// This list must be kept in sync with
  /// <see cref="RichTextViewer.Avalonia.Controls.RichTextViewer.AllowedUrlSchemes"/>. A
  /// scheme that appears here but not in <c>AllowedHyperlinkSchemes</c> will be accepted
  /// on click but never detected in text. A scheme in <c>AllowedHyperlinkSchemes</c> but
  /// not here will be detected and displayed as a hyperlink but silently refused when
  /// clicked.
  /// <para>
  /// <c>mailto</c> must always be present in this list for <c>mailto:</c> links to be
  /// openable; the parser detects <c>mailto:</c> unconditionally.
  /// </para>
  /// </remarks>
  public IReadOnlyList<string> AllowedUrlSchemes { get; init; } =
    ["http", "https", "ftp", "mailto"];

  /// <summary>
  /// Gets a list of custom span renderers that are applied in addition to the built-in renderers.
  /// </summary>
  public IReadOnlyList<ISpanRenderer> CustomRenderers { get; init; } = [];
}
