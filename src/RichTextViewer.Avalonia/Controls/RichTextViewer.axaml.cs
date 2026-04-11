using System.Diagnostics;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Documents;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Input.Platform;
using global::Avalonia.Interactivity;
using global::Avalonia.Media;
using global::Avalonia.Media.TextFormatting;
using RichTextViewer.Avalonia.Model;
using RichTextViewer.Avalonia.Parsing;
using RichTextViewer.Avalonia.Rendering;
using RichTextViewer.Avalonia.Security;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using ViewerRenderOptions = RichTextViewer.Avalonia.Rendering.RenderOptions;


namespace RichTextViewer.Avalonia.Controls;

/// <summary>
/// A read-only rich text viewer control that displays plain text with optional hyperlink
/// detection, inline Markdown formatting, and quote-depth styling.
/// </summary>
/// <remarks>
/// <para>
/// The control re-parses and re-renders its content whenever any rendering property changes.
/// Changes to <see cref="FindTerm"/> are debounced by 150 ms to avoid excessive re-renders
/// during incremental keyboard input.
/// </para>
/// <para>
/// Default colour resources are defined in
/// <c>avares://RichTextViewer.Avalonia/Styles/Styles.axaml</c> and can be overridden by the
/// host application. All colours participate in Avalonia's light/dark theme switching through
/// <c>DynamicResource</c>.
/// </para>
/// </remarks>
public partial class RichTextViewer : UserControl
{
  /// <summary>
  /// When <see langword="true"/>, the control will scroll to the top of the content on
  /// the next layout pass. Set to <see langword="true"/> by <see cref="ScrollToTop"/>
  /// when <c>_scrollViewer</c> is not yet available. Reset to <see langword="false"/>
  /// after the pending scroll is executed in <see cref="OnAttachedToVisualTree"/>.
  /// </summary>
  private bool _pendingScrollToTop;

  // ---------------------------------------------------------------------------
  // Avalonia styled properties
  // ---------------------------------------------------------------------------

  /// <summary>The backing store for <see cref="Text"/>.</summary>
  /// <remarks>
  /// Parsing and rendering are performed synchronously on the Avalonia UI thread.
  /// Very large values (beyond approximately 500 KB or 10,000 lines) may cause a
  /// perceptible UI freeze on modest hardware. Consuming applications should
  /// truncate or page large inputs before assigning them to this property.
  /// </remarks>
  public static readonly StyledProperty<string> TextProperty =
    AvaloniaProperty.Register<RichTextViewer, string>(nameof(Text), defaultValue: string.Empty);

  /// <summary>The backing store for <see cref="EnableHyperlinks"/>.</summary>
  public static readonly StyledProperty<bool> EnableHyperlinksProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(nameof(EnableHyperlinks), defaultValue: true);

  /// <summary>The backing store for <see cref="EnableMarkdownInline"/>.</summary>
  public static readonly StyledProperty<bool> EnableMarkdownInlineProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(nameof(EnableMarkdownInline), defaultValue: true);

  /// <summary>The backing store for <see cref="EnableQuoteStyling"/>.</summary>
  public static readonly StyledProperty<bool> EnableQuoteStylingProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(nameof(EnableQuoteStyling), defaultValue: true);

  /// <summary>The backing store for <see cref="WordWrap"/>.</summary>
  public static readonly StyledProperty<bool> WordWrapProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(nameof(WordWrap), defaultValue: true);

  /// <summary>The backing store for <see cref="FindTerm"/>.</summary>
  public static readonly StyledProperty<string?> FindTermProperty =
    AvaloniaProperty.Register<RichTextViewer, string?>(nameof(FindTerm), defaultValue: null);

  /// <summary>The backing store for <see cref="MessageFontFamily"/>.</summary>
  public static readonly StyledProperty<FontFamily> MessageFontFamilyProperty =
    AvaloniaProperty.Register<RichTextViewer, FontFamily>(
      nameof(MessageFontFamily), defaultValue: FontFamily.Default);

  /// <summary>The backing store for <see cref="MessageFontSize"/>.</summary>
  public static readonly StyledProperty<double> MessageFontSizeProperty =
    AvaloniaProperty.Register<RichTextViewer, double>(nameof(MessageFontSize), defaultValue: 14.0);

  /// <summary>The backing store for <see cref="MessageLineHeight"/>.</summary>
  public static readonly StyledProperty<double> MessageLineHeightProperty =
    AvaloniaProperty.Register<RichTextViewer, double>(nameof(MessageLineHeight), defaultValue: 22.0);

  /// <summary>The backing store for <see cref="QuoteDepth1Indent"/>.</summary>
  public static readonly StyledProperty<double> QuoteDepth1IndentProperty =
    AvaloniaProperty.Register<RichTextViewer, double>(nameof(QuoteDepth1Indent), defaultValue: 0.0);

  /// <summary>The backing store for <see cref="QuoteDepth2Indent"/>.</summary>
  public static readonly StyledProperty<double> QuoteDepth2IndentProperty =
    AvaloniaProperty.Register<RichTextViewer, double>(nameof(QuoteDepth2Indent), defaultValue: 16.0);

  /// <summary>The backing store for <see cref="QuoteDepth3Indent"/>.</summary>
  public static readonly StyledProperty<double> QuoteDepth3IndentProperty =
    AvaloniaProperty.Register<RichTextViewer, double>(nameof(QuoteDepth3Indent), defaultValue: 32.0);

  /// <summary>The backing store for <see cref="MessageForeground"/>.</summary>
  public static readonly StyledProperty<IBrush> MessageForegroundProperty =
    AvaloniaProperty.Register<RichTextViewer, IBrush>(
      nameof(MessageForeground), defaultValue: Brushes.Black);

  /// <summary>The backing store for <see cref="HyperlinkBrush"/>.</summary>
  public static readonly StyledProperty<IBrush> HyperlinkBrushProperty =
    AvaloniaProperty.Register<RichTextViewer, IBrush>(
      nameof(HyperlinkBrush), defaultValue: Brushes.RoyalBlue);

  /// <summary>The backing store for <see cref="VisitedHyperlinkBrush"/>.</summary>
  public static readonly StyledProperty<IBrush?> VisitedHyperlinkBrushProperty =
    AvaloniaProperty.Register<RichTextViewer, IBrush?>(nameof(VisitedHyperlinkBrush), defaultValue: null);

  /// <summary>The backing store for <see cref="IsUrlVisited"/>.</summary>
  public static readonly StyledProperty<Func<string, bool>?> IsUrlVisitedProperty =
    AvaloniaProperty.Register<RichTextViewer, Func<string, bool>?>(nameof(IsUrlVisited), defaultValue: null);

  /// <summary>The backing store for <see cref="UnderlineHyperlinks"/>.</summary>
  public static readonly StyledProperty<bool> UnderlineHyperlinksProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(nameof(UnderlineHyperlinks), defaultValue: true);

  /// <summary>The backing store for <see cref="DetectStrikethrough"/>.</summary>
  public static readonly StyledProperty<bool> DetectStrikethroughProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(nameof(DetectStrikethrough), defaultValue: false);

  /// <summary>The backing store for <see cref="DetectCode"/>.</summary>
  public static readonly StyledProperty<bool> DetectCodeProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(nameof(DetectCode), defaultValue: false);

  /// <summary>The backing store for <see cref="DetectPreformatted"/>.</summary>
  public static readonly StyledProperty<bool> DetectPreformattedProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(nameof(DetectPreformatted), defaultValue: false);

  /// <summary>The backing store for <see cref="MonospaceFontFamily"/>.</summary>
  public static readonly StyledProperty<FontFamily> MonospaceFontFamilyProperty =
    AvaloniaProperty.Register<RichTextViewer, FontFamily>(
      nameof(MonospaceFontFamily), defaultValue: FontFamily.Default);

  /// <summary>The backing store for <see cref="CodeBackgroundBrush"/>.</summary>
  public static readonly StyledProperty<IBrush?> CodeBackgroundBrushProperty =
    AvaloniaProperty.Register<RichTextViewer, IBrush?>(nameof(CodeBackgroundBrush), defaultValue: null);

  /// <summary>The backing store for <see cref="ParserOptions.CustomDetectors"/>.</summary>
  public static readonly StyledProperty<IReadOnlyList<ISpanDetector>> CustomDetectorsProperty =
    AvaloniaProperty.Register<RichTextViewer, IReadOnlyList<ISpanDetector>>(
      nameof(CustomDetectors), defaultValue: []);

  /// <summary>The backing store for <see cref="CustomRenderers"/>.</summary>
  public static readonly StyledProperty<IReadOnlyList<ISpanRenderer>> CustomRenderersProperty =
    AvaloniaProperty.Register<RichTextViewer, IReadOnlyList<ISpanRenderer>>(
      nameof(CustomRenderers), defaultValue: []);

  /// <summary>The backing store for <see cref="AllowedUrlSchemes"/>.</summary>
  public static readonly StyledProperty<IReadOnlyList<string>> AllowedUrlSchemesProperty =
    AvaloniaProperty.Register<RichTextViewer, IReadOnlyList<string>>(
      nameof(AllowedUrlSchemes),
      defaultValue: ["http", "https", "ftp", "mailto"]);

  /// <summary>The backing store for <see cref="DetectInitialsQuoting"/>.</summary>
  public static readonly StyledProperty<bool> DetectInitialsQuotingProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(
      nameof(DetectInitialsQuoting), defaultValue: false);

  /// <summary>The backing store for <see cref="DetectDashQuoting"/>.</summary>
  public static readonly StyledProperty<bool> DetectDashQuotingProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(
      nameof(DetectDashQuoting), defaultValue: false);

  /// <summary>The backing store for <see cref="KeepInitialsInQuoteText"/>.</summary>
  public static readonly StyledProperty<bool> KeepInitialsInQuoteTextProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(
      nameof(KeepInitialsInQuoteText), defaultValue: false);

  /// <summary>The backing store for <see cref="InitialsDelimiter"/>.</summary>
  public static readonly StyledProperty<string> InitialsDelimiterProperty =
    AvaloniaProperty.Register<RichTextViewer, string>(
      nameof(InitialsDelimiter), defaultValue: ">");

  /// <summary>The backing store for <see cref="EmptyQuoteLineIsBlank"/>.</summary>
  public static readonly StyledProperty<bool> EmptyQuoteLineIsBlankProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(
      nameof(EmptyQuoteLineIsBlank), defaultValue: false);

  /// <summary>The backing store for <see cref="DetectDecorativeDividers"/>.</summary>
  public static readonly StyledProperty<bool> DetectDecorativeDividersProperty =
    AvaloniaProperty.Register<RichTextViewer, bool>(
      nameof(DetectDecorativeDividers), defaultValue: true);

  // ---------------------------------------------------------------------------
  // Public CLR property wrappers
  // ---------------------------------------------------------------------------

  /// <summary>Gets or sets the raw text content to display.</summary>
  public string Text
  {
    get => GetValue(TextProperty);
    set => SetValue(TextProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether URLs in the text are detected and rendered
  /// as clickable hyperlinks.
  /// </summary>
  public bool EnableHyperlinks
  {
    get => GetValue(EnableHyperlinksProperty);
    set => SetValue(EnableHyperlinksProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether inline Markdown syntax (<c>**bold**</c>,
  /// <c>*italic*</c>) is detected and rendered with the corresponding font styling.
  /// </summary>
  public bool EnableMarkdownInline
  {
    get => GetValue(EnableMarkdownInlineProperty);
    set => SetValue(EnableMarkdownInlineProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether lines beginning with <c>&gt;</c> characters
  /// are styled as quoted text with a depth-coloured left border.
  /// </summary>
  /// <remarks>
  /// When both this property and <see cref="DetectPreformatted"/> are enabled
  /// simultaneously, a line beginning with a single space followed immediately by
  /// <c>&gt;</c> will be classified as preformatted rather than quoted, because
  /// preformatted detection runs before quote detection. This is a known limitation;
  /// the two features target different content conventions and are not designed to
  /// be combined.
  /// </remarks>
  public bool EnableQuoteStyling
  {
    get => GetValue(EnableQuoteStylingProperty);
    set => SetValue(EnableQuoteStylingProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether lines wrap at the container boundary.
  /// When <see langword="false"/>, the content scrolls horizontally.
  /// </summary>
  public bool WordWrap
  {
    get => GetValue(WordWrapProperty);
    set => SetValue(WordWrapProperty, value);
  }

  /// <summary>
  /// Gets or sets the current find term. All case-insensitive matches are highlighted in
  /// the rendered output. Changes are debounced by 150 ms before triggering a re-render.
  /// Set to <see langword="null"/> or an empty string to clear highlighting.
  /// </summary>
  public string? FindTerm
  {
    get => GetValue(FindTermProperty);
    set => SetValue(FindTermProperty, value);
  }

  /// <summary>Gets or sets the font family applied to every rendered line.</summary>
  public FontFamily MessageFontFamily
  {
    get => GetValue(MessageFontFamilyProperty);
    set => SetValue(MessageFontFamilyProperty, value);
  }

  /// <summary>
  /// Gets or sets the font size, in device-independent pixels, applied to every rendered line.
  /// </summary>
  public double MessageFontSize
  {
    get => GetValue(MessageFontSizeProperty);
    set => SetValue(MessageFontSizeProperty, value);
  }

  /// <summary>
  /// Gets or sets the fixed height, in device-independent pixels, used for blank-line spacer
  /// elements.
  /// </summary>
  public double MessageLineHeight
  {
    get => GetValue(MessageLineHeightProperty);
    set => SetValue(MessageLineHeightProperty, value);
  }

  /// <summary>
  /// Gets or sets the foreground brush applied to normal (non-quoted) lines.
  /// </summary>
  public IBrush MessageForeground
  {
    get => GetValue(MessageForegroundProperty);
    set => SetValue(MessageForegroundProperty, value);
  }

  /// <summary>
  /// Gets or sets the brush used to colour hyperlink text.
  /// </summary>
  public IBrush HyperlinkBrush
  {
    get => GetValue(HyperlinkBrushProperty);
    set => SetValue(HyperlinkBrushProperty, value);
  }

  /// <summary>
  /// Gets or sets the brush used to colour hyperlink text for URLs that have been visited.
  /// When <see langword="null"/>, visited links render using <see cref="HyperlinkBrush"/>.
  /// Both this property and <see cref="IsUrlVisited"/> must be set for visited colouring
  /// to take effect.
  /// </summary>
  public IBrush? VisitedHyperlinkBrush
  {
    get => GetValue(VisitedHyperlinkBrushProperty);
    set => SetValue(VisitedHyperlinkBrushProperty, value);
  }

  /// <summary>
  /// Gets or sets a delegate invoked at render time with each hyperlink URL to determine
  /// whether it has been visited. Visited-URL tracking is entirely the consuming
  /// application's responsibility; the library never stores, reads, or writes visited state.
  /// When <see langword="null"/>, all hyperlinks render using <see cref="HyperlinkBrush"/>.
  /// </summary>
  public Func<string, bool>? IsUrlVisited
  {
    get => GetValue(IsUrlVisitedProperty);
    set => SetValue(IsUrlVisitedProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether hyperlinks are underlined.
  /// When <see langword="false"/>, hyperlinks retain their brush colour and click behaviour
  /// but are rendered without an underline decoration.
  /// Defaults to <see langword="true"/>.
  /// </summary>
  public bool UnderlineHyperlinks
  {
    get => GetValue(UnderlineHyperlinksProperty);
    set => SetValue(UnderlineHyperlinksProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether <c>~~text~~</c> is detected and rendered
  /// with strikethrough styling.
  /// </summary>
  public bool DetectStrikethrough
  {
    get => GetValue(DetectStrikethroughProperty);
    set => SetValue(DetectStrikethroughProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether <c>`code`</c> is detected and rendered
  /// with monospace font and optional background tint.
  /// </summary>
  public bool DetectCode
  {
    get => GetValue(DetectCodeProperty);
    set => SetValue(DetectCodeProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether lines beginning with a single leading space
  /// are rendered as preformatted text (Gopher convention).
  /// </summary>
  /// <remarks>
  /// When both this property and <see cref="EnableQuoteStyling"/> are enabled
  /// simultaneously, a line beginning with a single space followed immediately by
  /// <c>&gt;</c> will be classified as preformatted rather than quoted, because
  /// preformatted detection runs before quote detection. This is a known limitation;
  /// the two features target different content conventions and are not designed to
  /// be combined.
  /// </remarks>
  public bool DetectPreformatted
  {
    get => GetValue(DetectPreformattedProperty);
    set => SetValue(DetectPreformattedProperty, value);
  }

  /// <summary>
  /// Gets or sets the font family used for inline code spans and preformatted lines.
  /// </summary>
  public FontFamily MonospaceFontFamily
  {
    get => GetValue(MonospaceFontFamilyProperty);
    set => SetValue(MonospaceFontFamilyProperty, value);
  }

  /// <summary>
  /// Gets or sets the background brush applied to inline code spans.
  /// When <see langword="null"/>, no background tint is applied.
  /// </summary>
  public IBrush? CodeBackgroundBrush
  {
    get => GetValue(CodeBackgroundBrushProperty);
    set => SetValue(CodeBackgroundBrushProperty, value);
  }

  /// <summary>
  /// Gets or sets the list of custom span detectors applied after all built-in detection
  /// passes. Detectors are applied in registration order. Each detector receives only
  /// <see cref="Model.SpanType.PlainText"/> spans; non-plain spans are passed through
  /// unchanged.
  /// </summary>
  public IReadOnlyList<ISpanDetector> CustomDetectors
  {
    get => GetValue(CustomDetectorsProperty);
    set => SetValue(CustomDetectorsProperty, value);
  }

  /// <summary>
  /// Gets or sets the list of custom span renderers applied after all built-in rendering
  /// passes. When a renderer's <see cref="ISpanRenderer.TargetType"/> matches a span's
  /// type, that renderer is used instead of the built-in styling. The first matching
  /// renderer wins.
  /// </summary>
  public IReadOnlyList<ISpanRenderer> CustomRenderers
  {
    get => GetValue(CustomRenderersProperty);
    set => SetValue(CustomRenderersProperty, value);
  }

  /// <summary>
  /// Gets or sets the URL schemes that are both detected as hyperlinks in text and
  /// permitted to be opened when clicked. Defaults to <c>http</c>, <c>https</c>,
  /// <c>ftp</c>, and <c>mailto</c>.
  /// </summary>
  /// <remarks>
  /// Each entry must be the bare scheme name without trailing colon or slashes
  /// (e.g., <c>"telnet"</c>, not <c>"telnet://"</c>). Scheme names are
  /// case-insensitive.
  /// <para>
  /// <c>mailto</c> must always be present for <c>mailto:</c> links to open correctly.
  /// The parser detects <c>mailto:</c> links unconditionally, but the click handler
  /// checks this list before launching.
  /// </para>
  /// <para>
  /// To support BBS, Gopher, IRC or other protocols, add their scheme names to this
  /// list. For example:
  /// <code>
  /// Viewer.AllowedUrlSchemes = ["http", "https", "ftp", "mailto", "telnet", "ssh", "gopher"];
  /// </code>
  /// </para>
  /// <para>
  /// Consuming applications can intercept any click before the library opens it by
  /// subscribing to <see cref="HyperlinkClicked"/> and setting
  /// <see cref="HyperlinkClickedEventArgs.Handled"/> to <see langword="true"/>.
  /// </para>
  /// <para>
  /// The following schemes are unconditionally blocked by the library regardless
  /// of this list and will never be launched: <c>javascript</c>, <c>data</c>,
  /// <c>vbscript</c>, <c>file</c>, <c>blob</c>, <c>ws</c>, and <c>wss</c>.
  /// Adding any of these to <see cref="AllowedUrlSchemes"/> will result in links
  /// being styled as clickable but silently non-functional on click.
  /// </para>
  /// </remarks>
  public IReadOnlyList<string> AllowedUrlSchemes
  {
    get => GetValue(AllowedUrlSchemesProperty);
    set => SetValue(AllowedUrlSchemesProperty, value);
  }

  /// <summary>
  /// Gets or sets the left indent margin, in device-independent pixels, applied to lines
  /// at quote depth 1 (a single leading <c>&gt;</c> character).
  /// </summary>
  public double QuoteDepth1Indent
  {
    get => GetValue(QuoteDepth1IndentProperty);
    set => SetValue(QuoteDepth1IndentProperty, value);
  }

  /// <summary>
  /// Gets or sets the left indent margin, in device-independent pixels, applied to lines
  /// at quote depth 2 (two leading <c>&gt;</c> characters).
  /// </summary>
  public double QuoteDepth2Indent
  {
    get => GetValue(QuoteDepth2IndentProperty);
    set => SetValue(QuoteDepth2IndentProperty, value);
  }

  /// <summary>
  /// Gets or sets the left indent margin, in device-independent pixels, applied to lines
  /// at quote depth 3 (three or more leading <c>&gt;</c> characters).
  /// </summary>
  public double QuoteDepth3Indent
  {
    get => GetValue(QuoteDepth3IndentProperty);
    set => SetValue(QuoteDepth3IndentProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether initials-style quote markers are
  /// detected (e.g. <c>AG&gt;</c>, <c>pF&gt;</c>, <c>Ni&gt;&gt;</c>).
  /// An initials token is one or two alphanumeric characters immediately followed
  /// by one or more <c>&gt;</c> characters, with no space between them.
  /// Defaults to <see langword="false"/>.
  /// </summary>
  public bool DetectInitialsQuoting
  {
    get => GetValue(DetectInitialsQuotingProperty);
    set => SetValue(DetectInitialsQuotingProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether dash-prefix quote markers are
  /// detected (e.g. <c>-&gt;</c>, <c>-&gt;&gt;</c>). The dash may be preceded
  /// by optional whitespace. The dash itself does not contribute to quote depth.
  /// Defaults to <see langword="false"/>.
  /// </summary>
  public bool DetectDashQuoting
  {
    get => GetValue(DetectDashQuotingProperty);
    set => SetValue(DetectDashQuotingProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether author initials are preserved in
  /// the rendered quote text when <see cref="DetectInitialsQuoting"/> is enabled.
  /// When <see langword="true"/>, the initials and <see cref="InitialsDelimiter"/>
  /// are prepended to the content. The initials and delimiter are rendered in the
  /// same colour as the quote depth border.
  /// Defaults to <see langword="false"/> (initials are stripped).
  /// </summary>
  public bool KeepInitialsInQuoteText
  {
    get => GetValue(KeepInitialsInQuoteTextProperty);
    set => SetValue(KeepInitialsInQuoteTextProperty, value);
  }

  /// <summary>
  /// Gets or sets the delimiter string appended after author initials in the
  /// rendered text when <see cref="KeepInitialsInQuoteText"/> is
  /// <see langword="true"/>. Defaults to <c>"&gt;"</c>.
  /// </summary>
  public string InitialsDelimiter
  {
    get => GetValue(InitialsDelimiterProperty);
    set => SetValue(InitialsDelimiterProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether quoted lines whose content is
  /// entirely empty or whitespace after stripping quote markers are rendered
  /// as blank spacers rather than as empty quoted lines with a visible
  /// left-border bar. Defaults to <see langword="false"/>.
  /// </summary>
  public bool EmptyQuoteLineIsBlank
  {
    get => GetValue(EmptyQuoteLineIsBlankProperty);
    set => SetValue(EmptyQuoteLineIsBlankProperty, value);
  }

  /// <summary>
  /// Gets or sets a value indicating whether lines beginning with a
  /// <c>&gt;</c> character whose content after stripping quote markers consists
  /// entirely of non-alphanumeric, non-whitespace characters are treated as
  /// decorative dividers and classified as normal text rather than quoted lines.
  /// Prevents lines such as <c>&gt;===&lt;</c> from being misclassified as quotes.
  /// Defaults to <see langword="true"/>.
  /// </summary>
  public bool DetectDecorativeDividers
  {
    get => GetValue(DetectDecorativeDividersProperty);
    set => SetValue(DetectDecorativeDividersProperty, value);
  }

  // ---------------------------------------------------------------------------
  // Events
  // ---------------------------------------------------------------------------

  /// <summary>
  /// Raised when the user clicks a hyperlink in the rendered content.
  /// </summary>
  /// <remarks>
  /// Three usage patterns are supported:
  /// <list type="bullet">
  ///   <item>
  ///     <b>No handler subscribed</b> — the library opens the URL in the system
  ///     browser automatically.
  ///   </item>
  ///   <item>
  ///     <b>Handler subscribed, <c>Handled</c> left false</b> — the handler runs
  ///     first (e.g. to log the click or update visited state), then the library
  ///     opens the URL in the system browser.
  ///   </item>
  ///   <item>
  ///     <b>Handler subscribed, <c>Handled</c> set to true</b> — the library does
  ///     not open the URL. The handler takes full responsibility, for example
  ///     showing a confirmation dialog before deciding whether to call
  ///     <c>Process.Start</c> or <c>TopLevel.Launcher.LaunchUriAsync</c>.
  ///   </item>
  /// </list>
  /// <para>
  /// On touchscreen devices, a hyperlink click may be silently discarded if the
  /// <c>SelectableTextBlock</c> containing the link has not yet completed its first
  /// layout pass when the tap arrives. A second tap will always succeed. This is a
  /// known limitation of hit-testing before Avalonia layout measurement is complete.
  /// </para>
  /// </remarks>
  public event EventHandler<HyperlinkClickedEventArgs>? HyperlinkClicked;

  // ---------------------------------------------------------------------------
  // Private fields
  // ---------------------------------------------------------------------------

  private ItemsControl? _linesControl;
  private ScrollViewer? _scrollViewer;
  private CancellationTokenSource? _findDebounceSource;

  // Multi-line text selection
  private List<(Control LineControl, SelectableTextBlock? Stb)> _lineInfos = new();
  private SelectableTextBlock? _selectionAnchorStb;
  private int _anchorPressCharPos;
  private bool _isMultiLineSelecting;
  private int _selectionMinLineIdx;
  private int _selectionMaxLineIdx;
  private int _selectionCurrentLineIdx;
  private int _selectionCurrentCharPos;
  private EventHandler<PointerPressedEventArgs>? _containerPointerPressedHandler;
  private EventHandler<PointerEventArgs>? _containerPointerMovedHandler;
  private EventHandler<PointerReleasedEventArgs>? _containerPointerReleasedHandler;
  private EventHandler<KeyEventArgs>? _keyDownTunnelHandler;
  private Window? _hostWindow;

  // Auto-scroll during drag
  private DispatcherTimer? _autoScrollTimer;
  private PointerEventArgs? _lastPointerArgs;
  private double _autoScrollDelta;

  // ---------------------------------------------------------------------------
  // Constructor
  // ---------------------------------------------------------------------------

  /// <summary>
  /// Initialises a new instance of <see cref="RichTextViewer"/>.
  /// </summary>
  public RichTextViewer()
  {
    InitializeComponent();
  }

  // ---------------------------------------------------------------------------
  // Avalonia overrides
  // ---------------------------------------------------------------------------

  /// <inheritdoc/>
  protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
  {
    base.OnAttachedToVisualTree(e);
    _scrollViewer = this.FindControl<ScrollViewer>("PART_ScrollViewer");
    _linesControl = this.FindControl<ItemsControl>("PART_Lines");

    Debug.WriteLineIf(_linesControl is null, 
      "[RichTextViewer] PART_Lines not found on attach — template may not be applied.");
    Debug.WriteLineIf(_scrollViewer is null, 
      "[RichTextViewer] PART_ScrollViewer not found on attach — template may not be applied.");

    if (_scrollViewer is not null)
    {
      _scrollViewer.HorizontalScrollBarVisibility = WordWrap
        ? ScrollBarVisibility.Disabled
        : ScrollBarVisibility.Auto;
    }

    RenderDocument();
    // Discard any debounce queued before attachment; render above is current.
    CancelFindDebounce();
    AttachMultiLineSelectionHandlers();

    _hostWindow = TopLevel.GetTopLevel(this) as Window;
    if (_hostWindow is not null)
    {
      _hostWindow.Activated   += OnWindowActivated;
      _hostWindow.Deactivated += OnWindowDeactivated;
    }

    if (_pendingScrollToTop)
    {
      _scrollViewer?.ScrollToHome();
      _pendingScrollToTop = false;
    }
  }

  /// <inheritdoc/>
  protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
  {
    base.OnPropertyChanged(change);

    if (change.Property == FindTermProperty)
    {
      ScheduleFindRender();
      return;
    }

    bool isRenderingProperty =
      change.Property == TextProperty
      || change.Property == EnableHyperlinksProperty
      || change.Property == EnableMarkdownInlineProperty
      || change.Property == EnableQuoteStylingProperty
      || change.Property == WordWrapProperty
      || change.Property == MessageFontFamilyProperty
      || change.Property == MessageFontSizeProperty
      || change.Property == MessageLineHeightProperty
      || change.Property == MessageForegroundProperty
      || change.Property == QuoteDepth1IndentProperty
      || change.Property == QuoteDepth2IndentProperty
      || change.Property == QuoteDepth3IndentProperty
      || change.Property == HyperlinkBrushProperty
      || change.Property == VisitedHyperlinkBrushProperty
      || change.Property == IsUrlVisitedProperty
      || change.Property == UnderlineHyperlinksProperty
      || change.Property == DetectStrikethroughProperty
      || change.Property == DetectCodeProperty
      || change.Property == DetectPreformattedProperty
      || change.Property == MonospaceFontFamilyProperty
      || change.Property == CodeBackgroundBrushProperty
      || change.Property == CustomDetectorsProperty
      || change.Property == CustomRenderersProperty
      || change.Property == AllowedUrlSchemesProperty
      || change.Property == DetectInitialsQuotingProperty
      || change.Property == DetectDashQuotingProperty
      || change.Property == KeepInitialsInQuoteTextProperty
      || change.Property == InitialsDelimiterProperty
      || change.Property == EmptyQuoteLineIsBlankProperty
      || change.Property == DetectDecorativeDividersProperty;

    if (isRenderingProperty)
    {
      CancelFindDebounce();

      if (change.Property == WordWrapProperty && _scrollViewer is not null)
      {
        _scrollViewer.HorizontalScrollBarVisibility = WordWrap
          ? ScrollBarVisibility.Disabled
          : ScrollBarVisibility.Auto;
      }

      RenderDocument();
    }
  }

  /// <inheritdoc/>
  protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
  {
    CancelFindDebounce();
    DetachMultiLineSelectionHandlers();

    if (_hostWindow is not null)
    {
      _hostWindow.Activated   -= OnWindowActivated;
      _hostWindow.Deactivated -= OnWindowDeactivated;
      _hostWindow = null;
    }

    base.OnDetachedFromVisualTree(e);

    _lineInfos.Clear();
    _selectionAnchorStb = null;
    _isMultiLineSelecting = false;
    _scrollViewer = null;
    _linesControl = null;
  }

  // ---------------------------------------------------------------------------
  // Public methods
  // ---------------------------------------------------------------------------

  /// <summary>
  /// Scrolls the viewer to the top of its content.
  /// </summary>
  public void ScrollToTop()
  {
    if (_scrollViewer is not null)
      _scrollViewer.ScrollToHome();
    else
      _pendingScrollToTop = true;
  }

  // ---------------------------------------------------------------------------
  // Private methods
  // ---------------------------------------------------------------------------

  private void ScheduleFindRender()
  {
    CancelFindDebounce();

    CancellationTokenSource source = new CancellationTokenSource();
    _findDebounceSource = source;

    ExecuteFindRenderAsync(source.Token);
  }

  private async void ExecuteFindRenderAsync(CancellationToken cancellationToken)
  {
    try
    {
      await Task.Delay(150, cancellationToken);
      // Guard against post-delay cancellation before starting the render.
      cancellationToken.ThrowIfCancellationRequested();
      RenderDocument();

      // Only clean up if we are still the active debounce cycle.
      // A newer ScheduleFindRender() call may have replaced _findDebounceSource
      // while Task.Delay was pending; in that case, leave it alone.
      if (_findDebounceSource is not null
          && _findDebounceSource.Token == cancellationToken)
      {
        _findDebounceSource?.Dispose();
        _findDebounceSource = null;
      }
    }
    catch (OperationCanceledException)
    {
      // Expected — a newer FindTerm change cancelled this debounce cycle.
      // The debounce was superseded by a more recent change -- nothing to do.
    }
    catch (Exception ex)
    {
      // A render failure must not crash the application.
      // Fail silently; the previous render state remains visible.
      Debug.WriteLine(
        $"[RichTextViewer] RenderDocument failed: {ex.GetType().Name}: {ex.Message}");
      
      // Only clean up if we still own the current debounce source.
      // A newer cycle may have already replaced _findDebounceSource.
      if (_findDebounceSource?.Token == cancellationToken)
      {
        _findDebounceSource?.Dispose();
        _findDebounceSource = null;
      }
    }
  }

  private void CancelFindDebounce()
  {
    try
    {
      _findDebounceSource?.Cancel();
    }
    finally
    {
      _findDebounceSource?.Dispose();
      _findDebounceSource = null;
    }
  }

  private void RenderDocument()
  {
    Debug.Assert(Dispatcher.UIThread.CheckAccess(),
      "[RichTextViewer] RenderDocument must be called on the Avalonia UI thread.");

    string rawText = Text ?? string.Empty;

    if (_linesControl is null)
      return;

    ParserOptions parserOptions = new ParserOptions
    {
      DetectHyperlinks     = EnableHyperlinks,
      DetectMarkdownInline = EnableMarkdownInline,
      DetectQuotes         = EnableQuoteStyling,
      DetectInitialsQuoting    = DetectInitialsQuoting,
      DetectDashQuoting        = DetectDashQuoting,
      KeepInitialsInQuoteText  = KeepInitialsInQuoteText,
      InitialsDelimiter        = InitialsDelimiter,
      EmptyQuoteLineIsBlank    = EmptyQuoteLineIsBlank,
      DetectDecorativeDividers = DetectDecorativeDividers,
      DetectStrikethrough  = DetectStrikethrough,
      DetectCode           = DetectCode,
      DetectPreformatted   = DetectPreformatted,
      CustomDetectors      = CustomDetectors,
      AllowedHyperlinkSchemes = AllowedUrlSchemes
        .Where(s => !string.Equals(s, "mailto", StringComparison.OrdinalIgnoreCase))
        .ToList(),
    };

    Debug.WriteLineIf(
      parserOptions.DetectHyperlinks
      && !AllowedUrlSchemes.Contains("mailto", StringComparer.OrdinalIgnoreCase),
      "[RichTextViewer] Warning: DetectHyperlinks is enabled but 'mailto' is not in " +
      "AllowedUrlSchemes. Mailto links will be detected and styled but will not open when clicked.");

    Debug.WriteLineIf(DetectPreformatted && EnableQuoteStyling,
      "[RichTextViewer] DetectPreformatted and EnableQuoteStyling are both enabled. " +
      "Lines beginning with a space followed by '>' will be classified as Preformatted, not Quoted.");

    ParsedDocument document = TextParser.Parse(rawText, parserOptions);

    ViewerRenderOptions renderOptions = new ViewerRenderOptions
    {
      WordWrap                 = WordWrap,
      FontFamily               = MessageFontFamily,
      FontSize                 = MessageFontSize,
      LineHeight               = MessageLineHeight,
      ForegroundBrush          = MessageForeground,
      QuoteDepth1Brush         = ResolveBrush("RichTextViewer.QuoteDepth1Brush", Brushes.ForestGreen),
      QuoteDepth2Brush         = ResolveBrush("RichTextViewer.QuoteDepth2Brush", Brushes.SteelBlue),
      QuoteDepth3Brush         = ResolveBrush("RichTextViewer.QuoteDepth3Brush", Brushes.SlateGray),
      HyperlinkBrush           = HyperlinkBrush,
      VisitedHyperlinkBrush    = VisitedHyperlinkBrush,
      IsUrlVisited             = IsUrlVisited,
      UnderlineHyperlinks      = UnderlineHyperlinks,
      HighlightBrush           = ResolveBrush("RichTextViewer.HighlightBrush",           Brushes.Yellow),
      HighlightForegroundBrush = ResolveBrush("RichTextViewer.HighlightForegroundBrush", Brushes.Black),
      FindTerm                 = FindTerm,
      QuoteDepth1Indent        = QuoteDepth1Indent,
      QuoteDepth2Indent        = QuoteDepth2Indent,
      QuoteDepth3Indent        = QuoteDepth3Indent,
      HyperlinkClickedCallback = OnHyperlinkActivated,
      MonospaceFontFamily      = MonospaceFontFamily,
      CodeBackgroundBrush      = CodeBackgroundBrush,
      CustomRenderers          = CustomRenderers,
      AllowedUrlSchemes        = AllowedUrlSchemes,
    };

    List<Control> lines = new List<Control>(DocumentRenderer.RenderLines(document, renderOptions));

    _lineInfos.Clear();
    foreach (Control control in lines)
    {
      SelectableTextBlock? stb = control as SelectableTextBlock
        ?? (control as Border)?.Child as SelectableTextBlock;
      _lineInfos.Add((control, stb));
    }

    foreach ((Control _, SelectableTextBlock? stb) in _lineInfos)
    {
      if (stb is not null)
        AttachCustomContextMenu(stb);
    }

    _selectionAnchorStb = null;
    _isMultiLineSelecting = false;

    _linesControl.ItemsSource = lines;
  }

  private void OnHyperlinkActivated(string url)
  {
    EventHandler<HyperlinkClickedEventArgs>? handler = HyperlinkClicked;
    if (handler is not null)
    {
      HyperlinkClickedEventArgs args = new HyperlinkClickedEventArgs(url);
      handler(this, args);
      if (args.Handled)
        return;
    }

    // Default behaviour: open the URL in the system browser.
    if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
      return;

    // Blocklist check — prevents launching of dangerous schemes even if the parser
    // fails to detect them.
    if (UrlSecurity.BlockedSchemes.Contains(uri.Scheme))
      return;

    // Allowlist check — defence-in-depth against schemes not caught by the parser.
    if (!AllowedUrlSchemes.Contains(uri.Scheme, StringComparer.OrdinalIgnoreCase))
      return;

    TopLevel? topLevel = TopLevel.GetTopLevel(this);
    if (topLevel?.Launcher is not null)
    {
      _ = topLevel.Launcher.LaunchUriAsync(uri);
    }
    else
    {
      try
      {
        Process.Start(new ProcessStartInfo { FileName = uri.AbsoluteUri, UseShellExecute = true });
      }
      catch (Exception)
      {
        // Silently discard if the OS cannot handle the URL scheme.
      }
    }
  }

  private IBrush ResolveBrush(string key, IBrush fallback)
  {
    if (this.TryFindResource(key, ActualThemeVariant, out object? value) && value is IBrush brush)
      return brush;
    return fallback;
  }

  // ---------------------------------------------------------------------------
  // Multi-line text selection
  // ---------------------------------------------------------------------------

  /// <summary>
  /// Attaches the pointer and keyboard handlers that implement cross-line text selection.
  /// Called once from <see cref="OnAttachedToVisualTree"/>.
  /// </summary>
  private void AttachMultiLineSelectionHandlers()
  {
    if (_linesControl is null)
      return;

    _containerPointerPressedHandler  = (_, e) => OnContainerPointerPressed(e);
    _containerPointerMovedHandler    = (_, e) => OnContainerPointerMoved(e);
    _containerPointerReleasedHandler = (_, e) => OnContainerPointerReleased(e);

    _linesControl.AddHandler(
      InputElement.PointerPressedEvent,
      _containerPointerPressedHandler,
      handledEventsToo: true);

    _linesControl.AddHandler(
      InputElement.PointerMovedEvent,
      _containerPointerMovedHandler,
      handledEventsToo: true);

    _linesControl.AddHandler(
      InputElement.PointerReleasedEvent,
      _containerPointerReleasedHandler,
      handledEventsToo: true);

    _keyDownTunnelHandler = (_, e) => OnKeyDownTunnel(e);
    this.AddHandler(InputElement.KeyDownEvent, _keyDownTunnelHandler, RoutingStrategies.Tunnel);
  }

  /// <summary>
  /// Removes the handlers attached by <see cref="AttachMultiLineSelectionHandlers"/>.
  /// Called from <see cref="OnDetachedFromVisualTree"/> before nulling <c>_linesControl</c>.
  /// </summary>
  private void DetachMultiLineSelectionHandlers()
  {
    StopAutoScroll();

    if (_linesControl is not null)
    {
      if (_containerPointerPressedHandler is not null)
        _linesControl.RemoveHandler(InputElement.PointerPressedEvent, _containerPointerPressedHandler);
      if (_containerPointerMovedHandler is not null)
        _linesControl.RemoveHandler(InputElement.PointerMovedEvent, _containerPointerMovedHandler);
      if (_containerPointerReleasedHandler is not null)
        _linesControl.RemoveHandler(InputElement.PointerReleasedEvent, _containerPointerReleasedHandler);
    }

    if (_keyDownTunnelHandler is not null)
      this.RemoveHandler(InputElement.KeyDownEvent, _keyDownTunnelHandler);

    _containerPointerPressedHandler  = null;
    _containerPointerMovedHandler    = null;
    _containerPointerReleasedHandler = null;
    _keyDownTunnelHandler            = null;
  }

  /// <summary>
  /// Records the <see cref="SelectableTextBlock"/> under the pointer as the selection anchor
  /// and clears any cross-line selection from a previous drag.
  /// </summary>
  private void OnContainerPointerPressed(PointerPressedEventArgs e)
  {
    if (!e.GetCurrentPoint(null).Properties.IsLeftButtonPressed)
      return;

    _selectionAnchorStb = FindStbAtPoint(e.GetPosition(this));
    // Read SelectionStart from the STB directly: the native press handler has already
    // applied its trailing-edge adjustment, so this matches the STB's own anchor position
    // exactly. Using HitTestChar here would produce an off-by-one discrepancy.
    _anchorPressCharPos = _selectionAnchorStb?.SelectionStart ?? 0;
    _isMultiLineSelecting = false;
    ClearNonAnchorSelections();
  }

  /// <summary>
  /// Extends the visual selection across lines as the pointer moves while the left
  /// button is held. Called via a bubble handler on <c>_linesControl</c>, so it
  /// receives events even though the anchor <see cref="SelectableTextBlock"/> holds
  /// pointer capture.
  /// </summary>
  private void OnContainerPointerMoved(PointerEventArgs e)
  {
    if (_selectionAnchorStb is null)
      return;

    if (!e.GetCurrentPoint(null).Properties.IsLeftButtonPressed)
      return;

    _lastPointerArgs = e;

    int anchorLineIdx  = FindAnchorLineIndex();
    if (anchorLineIdx < 0)
      return;

    // FindLineIndexAtPoint now clamps to the nearest edge line rather than
    // returning -1, so currentLineIdx is always a valid index.
    int currentLineIdx = FindLineIndexAtPoint(e.GetPosition(this));

    if (currentLineIdx == anchorLineIdx)
    {
      // Cursor has returned to the anchor line. Collapse the selection down to
      // the anchor using UpdateCrossLineSelections so _selectionCurrentLineIdx
      // stays in sync and the anchor's own native highlight is preserved.
      if (_isMultiLineSelecting)
      {
        UpdateCrossLineSelections(anchorLineIdx, anchorLineIdx, e);
        _isMultiLineSelecting = false;
      }
      StopAutoScroll();
      return;
    }

    // Guard against accidental vertical wander when dragging horizontally.
    // The native SelectableTextBlock Y-clamps the hit-test when the pointer
    // is just outside the control's bounds, producing the correct single-line
    // backward or forward selection on its own. Only commit to multi-line mode
    // once the cursor has clearly moved beyond the anchor line by a small fixed
    // margin; until then leave the native handling undisturbed.
    // Bug 1 fix: use a small fixed pixel constant instead of half the line
    // height, which previously created a dead zone inside the adjacent line.
    const double HysteresisMarginDips = 4.0;
    Control anchorControl  = _lineInfos[anchorLineIdx].LineControl;
    Point?  anchorOrigin   = anchorControl.TranslatePoint(new Point(0, 0), this);
    if (anchorOrigin is not null)
    {
      double cursorY        = e.GetPosition(this).Y;
      double extendedTop    = anchorOrigin.Value.Y - HysteresisMarginDips;
      double extendedBottom = anchorOrigin.Value.Y + anchorControl.Bounds.Height + HysteresisMarginDips;

      if (cursorY >= extendedTop && cursorY <= extendedBottom)
      {
        // Cursor is only marginally outside the anchor line — stay single-line.
        if (_isMultiLineSelecting)
        {
          UpdateCrossLineSelections(anchorLineIdx, anchorLineIdx, e);
          _isMultiLineSelecting = false;
        }
        StopAutoScroll();
        return;
      }
    }

    bool wasMultiLine = _isMultiLineSelecting;
    _isMultiLineSelecting = true;
    UpdateCrossLineSelections(anchorLineIdx, currentLineIdx, e);

    // On the first tick into multi-line mode the anchor STB still holds pointer capture
    // and may apply a deferred internal property-change that overrides our SelectionStart.
    // Post a low-priority reapply so it fires after any queued STB work settles.
    if (!wasMultiLine)
      Dispatcher.UIThread.Post(
        () => { if (_isMultiLineSelecting) ReapplyMultiLineSelectionVisuals(); },
        DispatcherPriority.Input);

    // Auto-scroll when cursor approaches the top or bottom of the viewport.
    UpdateAutoScroll(e);
  }

  /// <summary>
  /// Stops the auto-scroll timer and clears the pending pointer position when the
  /// left button is released.
  /// </summary>
  private void OnContainerPointerReleased(PointerReleasedEventArgs e)
  {
    _lastPointerArgs = null;
    StopAutoScroll();
  }

  /// <summary>
  /// Intercepts Ctrl+C in the tunnel phase and copies the full multi-line selection
  /// to the clipboard, preserving blank lines. When only a single line is selected
  /// the event is not handled, allowing <see cref="SelectableTextBlock"/>'s native
  /// copy handler to run instead.
  /// </summary>
  private void OnKeyDownTunnel(KeyEventArgs e)
  {
    if (!_isMultiLineSelecting)
      return;

    // Escape clears the entire multi-line selection.
    if (e.Key == Key.Escape)
    {
      ClearAllSelections();
      _isMultiLineSelecting = false;
      _selectionAnchorStb   = null;
      e.Handled = true;
      return;
    }

    bool isCopy = e.Key == Key.C
      && e.KeyModifiers.HasFlag(KeyModifiers.Control)
      && !e.KeyModifiers.HasFlag(KeyModifiers.Alt)
      && !e.KeyModifiers.HasFlag(KeyModifiers.Shift);

    if (!isCopy)
      return;

    string joined = BuildMultiLineSelectionText();
    TopLevel? topLevel = TopLevel.GetTopLevel(this);
    if (topLevel?.Clipboard is not null)
      _ = topLevel.Clipboard.SetTextAsync(joined);

    e.Handled = true;
  }

  /// <summary>
  /// Builds the combined selected text from all lines in the current cross-line
  /// selection range, joining them with newline characters. Blank lines where no
  /// <see cref="SelectableTextBlock"/> exists contribute an empty entry.
  /// </summary>
  private string BuildMultiLineSelectionText()
  {
    int anchorIdx = FindAnchorLineIndex();
    if (anchorIdx < 0)
      return string.Empty;

    bool draggingDown = _selectionCurrentLineIdx > anchorIdx;
    List<string> parts = new List<string>();

    for (int i = _selectionMinLineIdx; i <= _selectionMaxLineIdx; i++)
    {
      SelectableTextBlock? stb = _lineInfos[i].Stb;
      if (stb is null)
      {
        parts.Add(string.Empty);
        continue;
      }

      string fullText = GetFullStbText(stb);

      if (ReferenceEquals(stb, _selectionAnchorStb))
      {
        int pressPos = Math.Min(_anchorPressCharPos, fullText.Length);
        parts.Add(draggingDown
          ? fullText.Substring(pressPos)
          : fullText.Substring(0, pressPos));
      }
      else if (i == _selectionCurrentLineIdx)
      {
        int curPos = Math.Min(_selectionCurrentCharPos, fullText.Length);
        parts.Add(draggingDown
          ? fullText.Substring(0, curPos)
          : fullText.Substring(curPos));
      }
      else
      {
        parts.Add(fullText);
      }
    }

    return string.Join("\n", parts);
  }

  /// <summary>
  /// Replaces the default <see cref="SelectableTextBlock"/> context menu with a
  /// custom one whose "Copy" item is aware of cross-line selection.
  /// </summary>
  /// <remarks>
  /// The selected text is snapped when the menu opens (before focus changes
  /// that follow can alter the visual selection state), so the Copy action
  /// always reflects the selection the user made.
  /// </remarks>
  private void AttachCustomContextMenu(SelectableTextBlock stb)
  {
    ContextMenu menu     = new ContextMenu();
    MenuItem    copyItem = new MenuItem { Header = "Copy" };

    // Text pre-captured at menu-open time, before focus leaves the STBs.
    string? snappedText = null;

    menu.Opening += (_, _) =>
    {
      // Capture the selection text before the ContextMenu takes focus, which
      // may clear or dim the native STB selection visuals.
      snappedText = _isMultiLineSelecting
        ? BuildMultiLineSelectionText()
        : GetSelectedText(stb);

      // Re-apply programmatic highlights so the selection remains visible
      // whilst the context menu is open. Post instead of calling directly so
      // the reapply runs after the context menu has taken focus and the anchor
      // STB's focus-loss handler has already cleared its visual selection.
      if (_isMultiLineSelecting)
        Dispatcher.UIThread.Post(ReapplyMultiLineSelectionVisuals, DispatcherPriority.Input);
    };

    menu.Closed += (_, _) =>
    {
      // Restore highlights when the menu is dismissed without clicking Copy.
      if (_isMultiLineSelecting)
        ReapplyMultiLineSelectionVisuals();
    };

    copyItem.Click += (_, _) =>
    {
      string text = snappedText ?? string.Empty;

      TopLevel? topLevel = TopLevel.GetTopLevel(this);
      if (topLevel?.Clipboard is not null)
        _ = topLevel.Clipboard.SetTextAsync(text);
    };

    menu.Items.Add(copyItem);
    stb.ContextMenu = menu;
  }

  /// <summary>
  /// Programmatically sets <see cref="SelectableTextBlock.SelectionStart"/> and
  /// <see cref="SelectableTextBlock.SelectionEnd"/> on every line to reflect the
  /// current cross-line drag extent, and records the current end position so that
  /// <see cref="BuildMultiLineSelectionText"/> can reconstruct selected text even
  /// after native STB events have altered the visual selection state.
  /// </summary>
  private void UpdateCrossLineSelections(int anchorIdx, int currentIdx, PointerEventArgs e)
  {
    int minIdx = Math.Min(anchorIdx, currentIdx);
    int maxIdx = Math.Max(anchorIdx, currentIdx);
    bool draggingDown = currentIdx > anchorIdx;

    _selectionMinLineIdx     = minIdx;
    _selectionMaxLineIdx     = maxIdx;
    _selectionCurrentLineIdx = currentIdx;

    // Pre-compute the hit character for the current (end) line once so it is
    // used consistently in the loop below and stored for later text extraction.
    SelectableTextBlock? currentStb = _lineInfos[currentIdx].Stb;
    int currentHitChar = currentStb is not null ? HitTestChar(currentStb, e) : 0;
    _selectionCurrentCharPos = currentHitChar;

    for (int i = 0; i < _lineInfos.Count; i++)
    {
      SelectableTextBlock? stb = _lineInfos[i].Stb;
      if (stb is null)
        continue;

      if (i < minIdx || i > maxIdx)
      {
        stb.SelectionStart = 0;
        stb.SelectionEnd   = 0;
        continue;
      }

      if (ReferenceEquals(stb, _selectionAnchorStb))
      {
        // Avalonia's native HitTestPoint clamps to the X position when the pointer Y
        // is outside the control's bounds. This corrupts the anchor selection end to
        // match the current X rather than the true line extent. We take explicit
        // control of the anchor line's selection to fix that.
        int clampedPressPos = Math.Min(_anchorPressCharPos, GetStbTextLength(stb));
        if (draggingDown)
        {
          stb.SelectionStart = clampedPressPos;
          stb.SelectionEnd   = GetStbTextLength(stb);
        }
        else
        {
          stb.SelectionStart = 0;
          stb.SelectionEnd   = clampedPressPos;
        }
        continue;
      }

      if (i == currentIdx)
      {
        if (draggingDown)
        {
          stb.SelectionStart = 0;
          stb.SelectionEnd   = currentHitChar;
        }
        else
        {
          stb.SelectionStart = currentHitChar;
          stb.SelectionEnd   = GetStbTextLength(stb);
        }
        continue;
      }

      // Line is fully inside the selected range.
      stb.SelectionStart = 0;
      stb.SelectionEnd   = GetStbTextLength(stb);
    }
  }

  /// <summary>
  /// Clears the programmatic selection on every <see cref="SelectableTextBlock"/> that
  /// is not the current anchor.
  /// </summary>
  private void ClearNonAnchorSelections()
  {
    foreach ((Control _, SelectableTextBlock? stb) in _lineInfos)
    {
      if (stb is null || ReferenceEquals(stb, _selectionAnchorStb))
        continue;

      stb.SelectionStart = 0;
      stb.SelectionEnd   = 0;
    }
  }

  /// <summary>
  /// Clears the programmatic selection on every <see cref="SelectableTextBlock"/>,
  /// including the anchor line. Used when discarding a multi-line selection entirely
  /// (e.g. via the Escape key).
  /// </summary>
  private void ClearAllSelections()
  {
    foreach ((Control _, SelectableTextBlock? stb) in _lineInfos)
    {
      if (stb is null)
        continue;

      stb.SelectionStart = 0;
      stb.SelectionEnd   = 0;
    }
  }

  /// <summary>
  /// Returns the index of <see cref="_selectionAnchorStb"/> in <see cref="_lineInfos"/>,
  /// or <c>-1</c> if not found (e.g. after a re-render invalidated the list).
  /// </summary>
  private int FindAnchorLineIndex()
  {
    for (int i = 0; i < _lineInfos.Count; i++)
    {
      if (ReferenceEquals(_lineInfos[i].Stb, _selectionAnchorStb))
        return i;
    }
    return -1;
  }

  /// <summary>
  /// Finds which line in <see cref="_lineInfos"/> contains <paramref name="posInViewer"/>.
  /// When the pointer is above the first line the method returns <c>0</c>; when below the
  /// last line it returns <c>_lineInfos.Count - 1</c>. This means the selection always
  /// reaches the document edges during a fast drag or when the cursor overshoots.
  /// </summary>
  private int FindLineIndexAtPoint(Point posInViewer)
  {
    if (_lineInfos.Count == 0)
      return -1;

    for (int i = 0; i < _lineInfos.Count; i++)
    {
      Control lineControl = _lineInfos[i].LineControl;
      Point? origin = lineControl.TranslatePoint(new Point(0, 0), this);
      if (origin is null)
        continue;

      Rect rect = new Rect(origin.Value, lineControl.Bounds.Size);
      if (rect.Contains(posInViewer))
        return i;
    }

    // Cursor is outside all line bounds — clamp to the nearest edge so the
    // selection can always reach the first or last line during a drag.
    // Determine which edge by comparing the cursor Y to the midpoint of the
    // document content (first-line top vs last-line bottom).
    Control firstControl = _lineInfos[0].LineControl;
    Point?  firstOrigin  = firstControl.TranslatePoint(new Point(0, 0), this);
    if (firstOrigin is not null && posInViewer.Y < firstOrigin.Value.Y)
      return 0;

    return _lineInfos.Count - 1;
  }

  /// <summary>
  /// Returns the <see cref="SelectableTextBlock"/> at <paramref name="posInViewer"/>,
  /// or <see langword="null"/> if the pointer is not over any line.
  /// </summary>
  private SelectableTextBlock? FindStbAtPoint(Point posInViewer)
  {
    for (int i = 0; i < _lineInfos.Count; i++)
    {
      Control lineControl = _lineInfos[i].LineControl;
      Point? origin = lineControl.TranslatePoint(new Point(0, 0), this);
      if (origin is null)
        continue;

      Rect rect = new Rect(origin.Value, lineControl.Bounds.Size);
      if (rect.Contains(posInViewer))
        return _lineInfos[i].Stb;
    }
    return null;
  }

  /// <summary>
  /// Hit-tests a pointer event against <paramref name="stb"/>'s text layout and
  /// returns the character index under the pointer, or <c>0</c> if the layout is
  /// not yet available.
  /// </summary>
  private static int HitTestChar(SelectableTextBlock stb, PointerEventArgs e)
  {
    TextLayout? layout = stb.TextLayout;
    if (layout is null)
      return 0;

    return layout.HitTestPoint(e.GetPosition(stb)).TextPosition;
  }

  /// <summary>
  /// Returns the total character length of all <see cref="Run"/> inlines in
  /// <paramref name="stb"/>.
  /// </summary>
  private static int GetStbTextLength(SelectableTextBlock stb) =>
    stb.Inlines?.OfType<Run>().Sum(r => r.Text?.Length ?? 0) ?? 0;

  /// <summary>
  /// Concatenates all <see cref="Run"/> inline text in <paramref name="stb"/> into a
  /// single string. Used when reconstructing the selected text from tracked state
  /// rather than from <see cref="SelectableTextBlock.SelectionStart"/> and
  /// <see cref="SelectableTextBlock.SelectionEnd"/>, which native events may have altered.
  /// </summary>
  private static string GetFullStbText(SelectableTextBlock stb) =>
    string.Concat((stb.Inlines ?? []).OfType<Run>().Select(r => r.Text ?? string.Empty));

  /// <summary>
  /// Re-applies the programmatic selection highlights on all lines in the current
  /// multi-line selection range. Called when the host window regains focus after the
  /// native <see cref="SelectableTextBlock"/> focus-loss handling has cleared the
  /// visual selection on non-focused lines.
  /// </summary>
  private void ReapplyMultiLineSelectionVisuals()
  {
    int anchorIdx = FindAnchorLineIndex();
    if (anchorIdx < 0)
      return;

    bool draggingDown = _selectionCurrentLineIdx > anchorIdx;

    for (int i = _selectionMinLineIdx; i <= _selectionMaxLineIdx; i++)
    {
      SelectableTextBlock? stb = _lineInfos[i].Stb;
      if (stb is null)
        continue;

      if (ReferenceEquals(stb, _selectionAnchorStb))
      {
        int pressPos = Math.Min(_anchorPressCharPos, GetStbTextLength(stb));
        stb.SelectionStart = draggingDown ? pressPos : 0;
        stb.SelectionEnd   = draggingDown ? GetStbTextLength(stb) : pressPos;
      }
      else if (i == _selectionCurrentLineIdx)
      {
        int curPos = Math.Min(_selectionCurrentCharPos, GetStbTextLength(stb));
        stb.SelectionStart = draggingDown ? 0 : curPos;
        stb.SelectionEnd   = draggingDown ? curPos : GetStbTextLength(stb);
      }
      else
      {
        stb.SelectionStart = 0;
        stb.SelectionEnd   = GetStbTextLength(stb);
      }
    }
  }

  /// <summary>
  /// Handles the host window's <c>Activated</c> event to restore
  /// the multi-line selection visual state after focus is returned to the
  /// application. The native <see cref="SelectableTextBlock"/> clears its visual
  /// selection when it loses focus; this handler re-applies the programmatic
  /// highlights held in the tracked selection fields.
  /// </summary>
  private void OnWindowActivated(object? sender, EventArgs e)
  {
    if (_isMultiLineSelecting)
      ReapplyMultiLineSelectionVisuals();
  }

  /// <summary>
  /// Handles the host window's <c>Deactivated</c> event to freeze the multi-line
  /// selection highlight while the window is inactive. The native
  /// <see cref="SelectableTextBlock"/> clears its visual selection when its parent
  /// window loses activation; posting a reapply ensures the highlight is restored
  /// after the STB's focus-loss handler runs.
  /// </summary>
  private void OnWindowDeactivated(object? sender, EventArgs e)
  {
    if (_isMultiLineSelecting)
      Dispatcher.UIThread.Post(ReapplyMultiLineSelectionVisuals, DispatcherPriority.Input);
  }

  // ---------------------------------------------------------------------------
  // Auto-scroll helpers
  // ---------------------------------------------------------------------------

  /// <summary>
  /// Threshold in device-independent pixels from the top or bottom edge of the
  /// scroll viewport within which auto-scrolling is activated during a drag.
  /// </summary>
  private const double AutoScrollZoneDips = 30.0;

  /// <summary>
  /// Examines whether the pointer is inside the auto-scroll zone at the top or
  /// bottom of the <see cref="ScrollViewer"/> and starts or stops the timer
  /// accordingly.
  /// </summary>
  private void UpdateAutoScroll(PointerEventArgs e)
  {
    if (_scrollViewer is null)
      return;

    Point posInScrollViewer = e.GetPosition(_scrollViewer);
    double viewportHeight   = _scrollViewer.Viewport.Height;

    if (posInScrollViewer.Y < AutoScrollZoneDips)
    {
      // Scroll up — delta proportional to how far into the zone the cursor is.
      double fraction = 1.0 - (posInScrollViewer.Y / AutoScrollZoneDips);
      _autoScrollDelta = -Math.Ceiling(fraction * 20.0);
      StartAutoScroll();
    }
    else if (posInScrollViewer.Y > viewportHeight - AutoScrollZoneDips)
    {
      // Scroll down.
      double fraction = 1.0 - ((viewportHeight - posInScrollViewer.Y) / AutoScrollZoneDips);
      _autoScrollDelta = Math.Ceiling(fraction * 20.0);
      StartAutoScroll();
    }
    else
    {
      StopAutoScroll();
    }
  }

  private void StartAutoScroll()
  {
    if (_autoScrollTimer is not null)
      return; // Already running; direction/delta updated by caller.

    _autoScrollTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(33), DispatcherPriority.Input, OnAutoScrollTick);
    _autoScrollTimer.Start();
  }

  private void StopAutoScroll()
  {
    if (_autoScrollTimer is null)
      return;

    _autoScrollTimer.Stop();
    _autoScrollTimer = null;
    _autoScrollDelta = 0;
  }

  /// <summary>
  /// Fires every ~33 ms while auto-scroll is active. Advances the
  /// <see cref="ScrollViewer"/> offset and re-evaluates the selection endpoint
  /// against the last known pointer position.
  /// </summary>
  private void OnAutoScrollTick(object? sender, EventArgs e)
  {
    if (_scrollViewer is null || _lastPointerArgs is null || _selectionAnchorStb is null)
    {
      StopAutoScroll();
      return;
    }

    // Advance scroll.
    Vector offset = _scrollViewer.Offset;
    _scrollViewer.Offset = new Vector(offset.X, Math.Max(0, offset.Y + _autoScrollDelta));

    // Re-evaluate selection with the cached pointer args now that the scroll
    // position has changed (line positions relative to the viewer have shifted).
    int anchorLineIdx = FindAnchorLineIndex();
    if (anchorLineIdx < 0)
    {
      StopAutoScroll();
      return;
    }

    int currentLineIdx = FindLineIndexAtPoint(_lastPointerArgs.GetPosition(this));
    if (currentLineIdx != anchorLineIdx)
      UpdateCrossLineSelections(anchorLineIdx, currentLineIdx, _lastPointerArgs);
  }

  /// <summary>
  /// Extracts the selected text from <paramref name="stb"/> by reading
  /// <see cref="SelectableTextBlock.SelectionStart"/>,
  /// <see cref="SelectableTextBlock.SelectionEnd"/>, and the concatenated
  /// <see cref="Run"/> inline text.
  /// </summary>
  private static string GetSelectedText(SelectableTextBlock stb)
  {
    int start = Math.Min(stb.SelectionStart, stb.SelectionEnd);
    int end   = Math.Max(stb.SelectionStart, stb.SelectionEnd);
    if (start == end)
      return string.Empty;

    string fullText = string.Concat(
      (stb.Inlines ?? []).OfType<Run>().Select(r => r.Text ?? string.Empty));

    end = Math.Min(end, fullText.Length);
    if (start >= end)
      return string.Empty;

    return fullText.Substring(start, end - start);
  }
}
