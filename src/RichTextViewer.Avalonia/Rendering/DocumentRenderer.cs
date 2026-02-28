using System.Diagnostics;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Documents;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.Media.TextFormatting;
using RichTextViewer.Avalonia.Find;
using RichTextViewer.Avalonia.Model;
using RichTextViewer.Avalonia.Security;

namespace RichTextViewer.Avalonia.Rendering;

/// <summary>
/// Converts a <see cref="ParsedDocument"/> into an ordered sequence of Avalonia
/// <see cref="Control"/> instances ready for display inside a panel or <c>ItemsControl</c>.
/// </summary>
/// <remarks>
/// The renderer is stateless. It may be called repeatedly on the same or different
/// documents without any shared state between calls.
/// </remarks>
public static class DocumentRenderer
{
  private static readonly Cursor HandCursor = new(StandardCursorType.Hand);
  private static readonly Cursor IbeamCursor = new(StandardCursorType.Ibeam);

  /// <summary>
  /// Renders every line in <paramref name="document"/> into a sequence of Avalonia controls.
  /// </summary>
  /// <remarks>
  /// <para>
  /// Each <see cref="ParsedLine"/> produces exactly one top-level control:
  /// <list type="bullet">
  ///   <item>Blank lines produce an empty <see cref="SelectableTextBlock"/> with a fixed height.</item>
  ///   <item>Quoted lines produce a <see cref="Border"/> with a left-side colour bar wrapping
  ///   the <see cref="SelectableTextBlock"/>.</item>
  ///   <item>Normal lines produce a <see cref="SelectableTextBlock"/> directly.</item>
  /// </list>
  /// </para>
  /// <para>
  /// When <see cref="RenderOptions.FindTerm"/> is set, <see cref="FindService.FindAll"/> is
  /// called exactly once and its results are consumed sequentially — the list is never sorted
  /// or re-queried per span.
  /// </para>
  /// <para>
  /// When calling this method directly (rather than via
  /// <see cref="RichTextViewer.Avalonia.Controls.RichTextViewer"/>), the caller is responsible
  /// for ensuring that <see cref="RenderOptions.AllowedUrlSchemes"/> is consistent with
  /// the <see cref="Parsing.ParserOptions.AllowedHyperlinkSchemes"/> that was used to
  /// produce <paramref name="document"/>. A scheme present in
  /// <see cref="Parsing.ParserOptions.AllowedHyperlinkSchemes"/> but absent from
  /// <see cref="RenderOptions.AllowedUrlSchemes"/> will be detected and styled as a
  /// clickable hyperlink in the rendered output, but clicking it will silently do
  /// nothing — the click-time allowlist check will reject the URL before it reaches
  /// the OS launcher.
  /// </para>
  /// <para>
  /// The <see cref="RichTextViewer.Avalonia.Controls.RichTextViewer"/> control handles this
  /// automatically: it derives <see cref="Parsing.ParserOptions.AllowedHyperlinkSchemes"/>
  /// from <see cref="RichTextViewer.Avalonia.Controls.RichTextViewer.AllowedUrlSchemes"/> at
  /// render time, keeping the two lists consistent.
  /// </para>
  /// </remarks>
  /// <param name="document">The parsed document to render.</param>
  /// <param name="options">Visual and behavioural parameters for the render pass.</param>
  /// <returns>
  /// An ordered sequence of controls, one per line in <paramref name="document"/>.
  /// </returns>
  public static IEnumerable<Control> RenderLines(ParsedDocument document, RenderOptions options)
  {
    // Collect all find matches in a single upfront query.
    // FindService guarantees document order (line asc, offset asc), so we walk
    // matchIndex forward only — no sorting, no per-span re-queries.
    IReadOnlyList<FindMatch> matches = !string.IsNullOrEmpty(options.FindTerm)
      ? FindService.FindAll(document, options.FindTerm, caseSensitive: false)
      : Array.Empty<FindMatch>();

    int matchIndex = 0;

    for (int lineIndex = 0; lineIndex < document.Lines.Count; lineIndex++)
    {
      ParsedLine line = document.Lines[lineIndex];

      if (line.Type == LineType.Blank)
      {
        yield return new SelectableTextBlock { Height = options.LineHeight };
        continue;
      }

      if (line.Type == LineType.Preformatted)
      {
        SelectableTextBlock preBlock = new SelectableTextBlock
        {
          FontFamily = options.MonospaceFontFamily,
          FontSize = options.FontSize,
          TextWrapping = TextWrapping.NoWrap,
          Foreground = options.ForegroundBrush,
        };
        if (line.Spans.Count > 0)
          preBlock.Inlines!.Add(new Run(line.Spans[0].Text));

        // Advance matchIndex past any find matches on this preformatted line.
        // Defensive advance — FindService currently excludes preformatted lines,
        // so no match will carry this LineIndex in practice. This guard ensures
        // correctness if that exclusion is ever relaxed in future.
        while (matchIndex < matches.Count && matches[matchIndex].LineIndex == lineIndex)
          matchIndex++;

        yield return preBlock;
        continue;
      }

      SelectableTextBlock textBlock = BuildTextBlock(line, lineIndex, matches, ref matchIndex, options);

      if (line.Type is LineType.QuoteDepth1 or LineType.QuoteDepth2 or LineType.QuoteDepth3)
      {
        IBrush quoteBrush = ResolveLineBrush(line.Type, options);

        double indentMargin = line.Type switch
        {
          LineType.QuoteDepth1 => options.QuoteDepth1Indent,
          LineType.QuoteDepth2 => options.QuoteDepth2Indent,
          LineType.QuoteDepth3 => options.QuoteDepth3Indent,
          _ => 0
        };

        yield return new Border
        {
          BorderBrush = quoteBrush,
          BorderThickness = new Thickness(3, 0, 0, 0),
          Padding = new Thickness(6, 0, 0, 0),
          Margin = new Thickness(indentMargin, 0, 0, 0),
          Child = textBlock,
          Classes = { "RichTextViewerQuoteBar" }
        };
      }
      else
      {
        yield return textBlock;
      }
    }
  }

  // ---------------------------------------------------------------------------
  // Private helpers
  // ---------------------------------------------------------------------------

  private static SelectableTextBlock BuildTextBlock(
    ParsedLine line,
    int lineIndex,
    IReadOnlyList<FindMatch> matches,
    ref int matchIndex,
    RenderOptions options)
  {
    SelectableTextBlock textBlock = new SelectableTextBlock
    {
      FontFamily = options.FontFamily,
      FontSize = options.FontSize,
      TextWrapping = options.WordWrap
        ? TextWrapping.Wrap
        : TextWrapping.NoWrap,
      Foreground = ResolveLineBrush(line.Type, options),
    };

    List<(Run Run, string Url)> hyperlinkRuns = new List<(Run, string)>();

    for (int spanIndex = 0; spanIndex < line.Spans.Count; spanIndex++)
    {
      TextSpan span = line.Spans[spanIndex];

      // Collect the consecutive matches belonging to this exact (lineIndex, spanIndex).
      // FindService guarantees order, so we simply advance the cursor.
      List<FindMatch> spanMatches = new();
      while (
        matchIndex < matches.Count
        && matches[matchIndex].LineIndex == lineIndex
        && matches[matchIndex].SpanIndex == spanIndex)
      {
        spanMatches.Add(matches[matchIndex]);
        matchIndex++;
      }

      foreach (Inline inline in BuildSpanInlines(span, spanMatches, textBlock, options, hyperlinkRuns))
      {
        textBlock.Inlines!.Add(inline);
      }
    }

    if (hyperlinkRuns.Count > 0)
      AttachHyperlinkInteraction(textBlock, hyperlinkRuns, options);

    return textBlock;
  }

  private static List<Inline> BuildSpanInlines(
    TextSpan span,
    List<FindMatch> spanMatches,
    SelectableTextBlock parentTextBlock,
    RenderOptions options,
    List<(Run Run, string Url)> hyperlinkRuns)
  {
    List<Inline> inlines = new();

    if (span.Type == SpanType.Hyperlink)
    {
      // FindService never produces a FindMatch pointing into a Hyperlink span,
      // so spanMatches will always be empty here — no guard required.
      inlines.Add(BuildHyperlinkRun(span, parentTextBlock, options, hyperlinkRuns));
      return inlines;
    }

    // Split the span text around find matches, emitting pre-match, highlight,
    // and post-match runs in document order.
    int pos = 0;

    foreach (FindMatch match in spanMatches)
    {
      if (match.CharOffset < 0 
        || match.Length < 0 
        || match.CharOffset + match.Length > span.Text.Length)
      {
        Debug.WriteLine(
          $"[RichTextViewer] FindMatch out of range for span (offset={match.CharOffset}, " +
          $"length={match.Length}, spanLength={span.Text.Length}); skipping.");
        continue;
      }

      if (match.CharOffset > pos)
      {
        string preText = span.Text.Substring(pos, match.CharOffset - pos);
        inlines.Add(CreateStyledRun(preText, span.Type, options));
      }

      string matchText = span.Text.Substring(match.CharOffset, match.Length);
      inlines.Add(CreateHighlightedRun(matchText, span.Type, options));

      pos = match.CharOffset + match.Length;
    }

    if (pos < span.Text.Length)
    {
      inlines.Add(CreateStyledRun(span.Text.Substring(pos), span.Type, options));
    }
    else if (inlines.Count == 0)
    {
      // Span has no text content and no find matches — emit an empty run as a
      // placeholder so the caller always receives at least one inline per
      // non-hyperlink span.
      inlines.Add(CreateStyledRun(span.Text, span.Type, options));
    }

    return inlines;
  }

  private static Run BuildHyperlinkRun(
    TextSpan span,
    SelectableTextBlock parentTextBlock,
    RenderOptions options,
    List<(Run Run, string Url)> hyperlinkRuns)
  {
    string url = span.Url ?? span.Text;

    // Visited URL tracking is delegated to the consuming application via IsUrlVisited.
    IBrush brush = (options.IsUrlVisited?.Invoke(url) == true && options.VisitedHyperlinkBrush is not null)
      ? options.VisitedHyperlinkBrush
      : options.HyperlinkBrush;

    Run run = new Run(span.Text)
    {
      Foreground = brush,
      TextDecorations = options.UnderlineHyperlinks ? TextDecorations.Underline : null,
    };

    // Cursor tracking is handled centrally by AttachHyperlinkCursorTracking,
    // which is registered once per SelectableTextBlock after all inlines are added.
    hyperlinkRuns.Add((run, url));

    return run;
  }

  /// <summary>
  /// Hit-tests a pointer position against all hyperlink runs in a
  /// <see cref="SelectableTextBlock"/> and returns the URL of the hyperlink
  /// under the pointer, or <see langword="null"/> if no hyperlink is hit.
  /// </summary>
  /// <remarks>
  /// Called from both <c>PointerMoved</c> (for cursor and hover tracking) and
  /// <c>PointerPressedEvent</c> (for touch and programmatic activation where no
  /// preceding <c>PointerMoved</c> event fires). Returns <see langword="null"/>
  /// if <c>TextLayout</c> is not yet available.
  /// </remarks>
  /// <param name="textBlock">The text block that hosts the hyperlink runs.</param>
  /// <param name="position">The pointer position relative to <paramref name="textBlock"/>.</param>
  /// <param name="hyperlinks">All hyperlink runs on this line, in document order.</param>
  /// <returns>The matched URL string, or <see langword="null"/> if no hyperlink was hit.</returns>
  private static string? HitTestHyperlink(
    SelectableTextBlock textBlock,
    Point position,
    IReadOnlyList<(Run Run, string Url)> hyperlinks)
  {
    TextLayout? layout = textBlock.TextLayout;
    if (layout is null)
    {
      Debug.WriteLine("[RichTextViewer] HitTestHyperlink: TextLayout is null; click discarded.");

      return null;
    }

    TextHitTestResult hitResult = layout.HitTestPoint(position);
    int hitPosition = hitResult.TextPosition;

    int charOffset = 0;

    // Invariant: all inlines produced by this renderer are Run instances.
    // Non-Run inlines (LineBreak, InlineUIContainer, etc.) are never emitted
    // by BuildSpanInlines or BuildHyperlinkRun. If a non-Run inline were present,
    // its character width would be excluded from charOffset, corrupting all
    // subsequent hyperlink hit regions. This invariant must be maintained if
    // the renderer is extended in future.
    foreach (Inline inline in textBlock.Inlines!)
    {
      if (inline is not Run run)
      {
        Debug.WriteLine(
          $"[RichTextViewer] HitTestHyperlink: skipping non-Run inline of type " +
          $"{inline.GetType().Name}. Hyperlink hit-regions on this line may be offset.");
        continue;
      }

      Debug.WriteLineIf(run.Text is null,
        "[RichTextViewer] HitTestHyperlink: a Run with null Text was encountered; " +
        "hyperlink hit-regions on this line may be incorrect.");

      int runLength = run.Text?.Length ?? 0;
      int runStart = charOffset;
      int runEnd = charOffset + runLength;

      foreach ((Run hyperlinkRun, string url) in hyperlinks)
      {
        if (ReferenceEquals(run, hyperlinkRun)
            && hitPosition >= runStart
            && hitPosition < runEnd)
        {
          return url;
        }
      }

      charOffset = runEnd;
    }

    return null;
  }

  /// <summary>
  /// Registers a single <c>PointerMoved</c> handler on <paramref name="textBlock"/> that
  /// changes the cursor to a hand pointer when the pointer is over a hyperlink run, and
  /// resets it to an arrow cursor otherwise.
  /// </summary>
  /// <remarks>
  /// Called once per <see cref="SelectableTextBlock"/> after all inlines have been added.
  /// Using one handler per text block instead of one per run prevents multiple handlers
  /// competing to set the cursor on lines that contain more than one hyperlink.
  /// </remarks>
  /// <param name="textBlock">The text block that hosts the hyperlink runs.</param>
  /// <param name="hyperlinks">All hyperlink runs on this line, in document order.</param>
  /// <param name="options">The current render options.</param>
  private static void AttachHyperlinkInteraction(
    SelectableTextBlock textBlock,
    IReadOnlyList<(Run Run, string Url)> hyperlinks,
    RenderOptions options)
  {
    // Track the URL currently under the pointer, updated by PointerMoved.
    // This avoids relying on TextLayout geometry at click time, which is
    // unreliable because TextLayout may not be fully measured on first click.
    string? hoveredUrl = null;

    textBlock.PointerMoved += (_, e) =>
    {
      Point position = e.GetPosition(textBlock);
      hoveredUrl = HitTestHyperlink(textBlock, position, hyperlinks);
      textBlock.Cursor = hoveredUrl is not null ? HandCursor : IbeamCursor;
    };

    textBlock.PointerExited += (_, _) =>
    {
      hoveredUrl = null;
      textBlock.Cursor = IbeamCursor;
    };

    textBlock.AddHandler(
      InputElement.PointerPressedEvent,
      (_, e) =>
      {
        if (!e.GetCurrentPoint(null).Properties.IsLeftButtonPressed)
          return;

        // Use hoveredUrl if available (mouse), otherwise hit-test directly (touch).
        string? url = hoveredUrl ?? HitTestHyperlink(
          textBlock, e.GetPosition(textBlock), hyperlinks);

        if (url is null || !IsAllowedScheme(url, options))
          return;

        if (options.HyperlinkClickedCallback is not null)
          options.HyperlinkClickedCallback(url);
        else
          OpenUrl(url, textBlock, options);
      },
      handledEventsToo: true
    );
  }

  private static Run CreateStyledRun(string text, SpanType spanType, RenderOptions options)
  {
    // Check custom renderers first, in registration order.
    // The first renderer whose TargetType matches wins; remaining renderers are skipped.
    foreach (ISpanRenderer renderer in options.CustomRenderers)
    {
      if (renderer.TargetType == spanType)
      {
        Run? rendered = renderer.Render(new TextSpan(text, spanType), options);
        if (rendered is not null)
          return rendered;

        // Renderer returned null (contract violation) — fall through to built-in styling.
        Debug.WriteLine(
          $"[RichTextViewer] {renderer.GetType().Name}.Render() returned null for " +
          $"SpanType.{spanType}; falling back to built-in styling.");
        break;
      }
    }

    Run run = new Run(text);
    ApplySpanStyling(run, spanType, options);
    return run;
  }

  private static Run CreateHighlightedRun(string text, SpanType spanType, RenderOptions options)
  {
    Run run = new Run(text)
    {
      Background = options.HighlightBrush,
      Foreground = options.HighlightForegroundBrush,
    };
    ApplySpanStyling(run, spanType, options);
    return run;
  }

  private static void ApplySpanStyling(Run run, SpanType spanType, RenderOptions options)
  {
    switch (spanType)
    {
      case SpanType.Bold:
        run.FontWeight = FontWeight.Bold;
        break;

      case SpanType.Italic:
        run.FontStyle = FontStyle.Italic;
        break;

      case SpanType.BoldItalic:
        // Render as bold + italic rather than silently dropping the text.
        run.FontWeight = FontWeight.Bold;
        run.FontStyle = FontStyle.Italic;
        break;

      case SpanType.Strikethrough:
        run.TextDecorations = TextDecorations.Strikethrough;
        break;

      case SpanType.Code:
        run.FontFamily = options.MonospaceFontFamily;
        if (options.CodeBackgroundBrush is not null)
          run.Background = options.CodeBackgroundBrush;
        break;
    }
  }

  private static IBrush ResolveLineBrush(LineType lineType, RenderOptions options) =>
    lineType switch
    {
      LineType.QuoteDepth1 => options.QuoteDepth1Brush,
      LineType.QuoteDepth2 => options.QuoteDepth2Brush,
      LineType.QuoteDepth3 => options.QuoteDepth3Brush,
      LineType.Preformatted => options.ForegroundBrush,
      _ => options.ForegroundBrush,
    };

  private static void OpenUrl(string url, Control anchor, RenderOptions options)
  {
    if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
      return;

    // Allowlist check — defence-in-depth against schemes not caught by the parser.
    if (!IsAllowedScheme(url, options))
      return;

    TopLevel? topLevel = TopLevel.GetTopLevel(anchor);
    if (topLevel?.Launcher is not null)
    {
      _ = topLevel.Launcher.LaunchUriAsync(uri);
    }
    else
    {
      try
      {
        Debug.WriteLine("[RichTextViewer] TopLevel.Launcher unavailable; falling back to Process.Start.");

        Process.Start(new ProcessStartInfo { FileName = uri.AbsoluteUri, UseShellExecute = true });
      }
      catch (Exception)
      {
        // Silently discard if the OS cannot handle the URL scheme.
      }
    }
  }

  private static bool IsAllowedScheme(string url, RenderOptions options)
  {
    if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
      return false;

    if (UrlSecurity.BlockedSchemes.Contains(uri.Scheme))
      return false;

    return options.AllowedUrlSchemes.Contains(uri.Scheme, StringComparer.OrdinalIgnoreCase);
  }
}
