namespace RichTextViewer.Avalonia.Parsing;

/// <summary>
/// Immutable options that control which inline features the <see cref="TextParser"/> detects
/// when processing a raw text document.
/// </summary>
public readonly record struct ParserOptions
{
  // Static backing field ensures all default ParserOptions instances share the same
  // IReadOnlyList<string> reference, which is required for record struct value equality.
  private static readonly IReadOnlyList<string> _defaultAllowedHyperlinkSchemes =
    ["http", "https", "ftp"];
  /// <summary>
  /// Gets a value indicating whether HTTP, HTTPS, and FTP hyperlinks are detected and
  /// emitted as <see cref="Model.SpanType.Hyperlink"/> spans.
  /// </summary>
  /// <value><see langword="true"/> if hyperlink detection is enabled; otherwise <see langword="false"/>.</value>
  public bool DetectHyperlinks { get; init; } = true;

  /// <summary>
  /// Gets a value indicating whether Markdown inline emphasis syntax
  /// (<c>***bold-italic***</c>, <c>**bold**</c>, <c>*italic*</c>, <c>_italic_</c>)
  /// is detected and emitted as styled spans.
  /// </summary>
  /// <value><see langword="true"/> if Markdown inline detection is enabled; otherwise <see langword="false"/>.</value>
  public bool DetectMarkdownInline { get; init; } = true;

  /// <summary>
  /// Gets a value indicating whether leading <c>&gt;</c> quote-prefix characters are
  /// detected and reflected in the line's <see cref="Model.LineType"/>.
  /// </summary>
  /// <value><see langword="true"/> if quote detection is enabled; otherwise <see langword="false"/>.</value>
  public bool DetectQuotes { get; init; } = true;

  /// <summary>
  /// Gets a value indicating whether <c>~~text~~</c> is detected and emitted as
  /// <see cref="Model.SpanType.Strikethrough"/> spans.
  /// Defaults to <see langword="false"/>.
  /// </summary>
  public bool DetectStrikethrough { get; init; } = false;

  /// <summary>
  /// Gets a value indicating whether <c>`code`</c> is detected and emitted as
  /// <see cref="Model.SpanType.Code"/> spans.
  /// Defaults to <see langword="false"/>.
  /// </summary>
  public bool DetectCode { get; init; } = false;

  /// <summary>
  /// Gets a value indicating whether lines beginning with a single leading space are
  /// detected and emitted as <see cref="Model.LineType.Preformatted"/> lines.
  /// Defaults to <see langword="false"/> to preserve existing behaviour for consumers
  /// that do not need Gopher-style preformatted text.
  /// </summary>
  public bool DetectPreformatted { get; init; } = false;

  /// <summary>
  /// Gets a value indicating whether initials-style quote markers are detected.
  /// An initials-style marker is one or two alphanumeric characters immediately
  /// followed by one or more <c>&gt;</c> characters, with no space between the
  /// characters and the <c>&gt;</c> (e.g. <c>AG&gt;</c>, <c>pF&gt;</c>,
  /// <c>Ni&gt;&gt;</c>).
  /// Defaults to <see langword="false"/>.
  /// </summary>
  /// <remarks>
  /// When combined with <see cref="DetectQuotes"/>, initials tokens and bare
  /// <c>&gt;</c> tokens are both counted toward quote depth on the same line.
  /// When this property is <see langword="false"/>, initials-style markers are
  /// treated as plain text.
  /// </remarks>
  public bool DetectInitialsQuoting { get; init; } = false;

  /// <summary>
  /// Gets a value indicating whether dash-prefix quote markers are detected.
  /// A dash-prefix marker is a <c>-</c> character (optionally preceded by
  /// whitespace) immediately followed by one or more <c>&gt;</c> characters
  /// (e.g. <c>-&gt;</c>, <c>-&gt;&gt;</c>).
  /// Defaults to <see langword="false"/>.
  /// </summary>
  /// <remarks>
  /// The dash character itself does not contribute to quote depth; only the
  /// <c>&gt;</c> characters following it are counted. Dash-prefix detection
  /// is independent of <see cref="DetectInitialsQuoting"/>.
  /// </remarks>
  public bool DetectDashQuoting { get; init; } = false;

  /// <summary>
  /// Gets a value indicating whether author initials are preserved in the
  /// rendered quote text when <see cref="DetectInitialsQuoting"/> is enabled.
  /// Defaults to <see langword="false"/> (initials are stripped).
  /// </summary>
  /// <remarks>
  /// When <see langword="true"/>, the initials and the <see cref="InitialsDelimiter"/>
  /// are prepended to the content string before rendering. The initials and delimiter
  /// are coloured the same as the quote depth brush because the entire
  /// <c>SelectableTextBlock</c> for a quoted line uses the quote foreground brush.
  /// When <see langword="false"/>, the initials are stripped and only the quoted
  /// text content is rendered.
  /// </remarks>
  public bool KeepInitialsInQuoteText { get; init; } = false;

  /// <summary>
  /// Gets the delimiter string shown after author initials in the rendered text
  /// when <see cref="KeepInitialsInQuoteText"/> is <see langword="true"/>.
  /// Defaults to <c>"&gt;"</c>.
  /// </summary>
  /// <remarks>
  /// For example, with the default delimiter, <c>AG&gt; some text</c> renders as
  /// <c>AG&gt; some text</c> in the quote colour. Set to an empty string to show
  /// only the initials with no separator.
  /// </remarks>
  public string InitialsDelimiter { get; init; } = ">";

  /// <summary>
  /// Gets a value indicating whether a quoted line whose content is entirely
  /// empty or whitespace after stripping the quote markers is rendered as a
  /// <see cref="Model.LineType.Blank"/> spacer rather than as an empty quoted
  /// line with a visible left-border bar.
  /// Defaults to <see langword="false"/> (empty quoted lines show the left-border bar).
  /// </summary>
  public bool EmptyQuoteLineIsBlank { get; init; } = false;

  /// <summary>
  /// Gets a value indicating whether lines that begin with a <c>&gt;</c> character
  /// but whose content after stripping quote markers consists entirely of
  /// non-alphanumeric, non-whitespace characters are treated as decorative
  /// dividers and classified as <see cref="Model.LineType.Normal"/> rather than
  /// as quoted lines.
  /// Defaults to <see langword="true"/>.
  /// </summary>
  /// <remarks>
  /// This prevents lines such as <c>&gt;===&lt;</c> or
  /// <c>&gt;------------------------------------&lt;</c> — which are commonly used
  /// as visual dividers in BBS messages — from being misclassified as depth-one
  /// quoted lines.
  /// </remarks>
  public bool DetectDecorativeDividers { get; init; } = true;

  /// <summary>
  /// Gets the URL schemes detected as hyperlinks, in addition to <c>mailto:</c>
  /// which is always detected regardless of this list.
  /// Defaults to <c>http</c>, <c>https</c>, and <c>ftp</c>.
  /// </summary>
  /// <remarks>
  /// Each entry must be the bare scheme name without trailing colon or slashes
  /// (e.g., <c>"telnet"</c>, not <c>"telnet://"</c>). Scheme names are
  /// case-insensitive. To support additional protocols such as <c>telnet</c>,
  /// <c>ssh</c>, <c>gemini</c>, or <c>gopher</c>, add them to this list on the
  /// consuming application's <see cref="RichTextViewer.Avalonia.Controls.RichTextViewer"/>
  /// via the <c>AllowedUrlSchemes</c> property.
  /// <para>
  /// <c>mailto:</c> uses a different URL pattern and is handled separately by the
  /// parser; it does not need to appear in this list.
  /// </para>
  /// <para>
  /// This list must be kept consistent with <see cref="RichTextViewer.Avalonia.Controls.RichTextViewer.AllowedUrlSchemes"/>.
  /// Schemes present here but absent from <see cref="RichTextViewer.Avalonia.Controls.RichTextViewer.AllowedUrlSchemes"/>
  /// will be detected and styled as clickable hyperlinks in the rendered output, but
  /// clicking them will silently do nothing — the click-time allowlist rejects them
  /// before they reach the OS launcher.
  /// </para>
  /// <para>
  /// Never add <c>javascript</c>, <c>data</c>, <c>vbscript</c>, <c>file</c>,
  /// <c>blob</c>, <c>ws</c>, or <c>wss</c> to this list.
  /// </para>
  /// </remarks>
  public IReadOnlyList<string> AllowedHyperlinkSchemes { get; init; } =
    _defaultAllowedHyperlinkSchemes;

  /// <summary>
  /// Initialises a new <see cref="ParserOptions"/> instance with all detection features enabled.
  /// </summary>
  public ParserOptions() { }

  /// <summary>
  /// Gets the default <see cref="ParserOptions"/> with all detection features enabled.
  /// </summary>
  public static ParserOptions Default { get; } = new ParserOptions();

  /// <summary>
  /// Gets a list of custom span detectors that are applied in addition to the built-in detectors.
  /// </summary>
  public IReadOnlyList<ISpanDetector> CustomDetectors { get; init; } = [];
}
