using System.Diagnostics;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Media;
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
    base.OnDetachedFromVisualTree(e);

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
}
