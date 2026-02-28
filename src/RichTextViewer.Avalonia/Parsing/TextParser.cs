using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.RegularExpressions;
using RichTextViewer.Avalonia.Model;

namespace RichTextViewer.Avalonia.Parsing;

/// <summary>
/// Provides static methods for parsing raw text into a structured <see cref="ParsedDocument"/>.
/// </summary>
/// <remarks>
/// The parser operates in a fixed per-line pipeline: blank detection, quote detection,
/// hyperlink detection, then Markdown inline detection. Each stage can be independently
/// disabled via <see cref="ParserOptions"/>.
/// </remarks>
public static class TextParser
{
  // ─── Compiled regular expressions ─────────────────────────────────────────

  private static readonly Regex LineBreakRegex =
    new Regex(@"\r\n|\r|\n", RegexOptions.Compiled);

  // Regex cache keyed on the sorted, pipe-joined scheme list.
  // Bounded to 32 entries; cleared when the limit is reached to prevent unbounded growth.
  // Access is thread-safe via ConcurrentDictionary.
  // Note: the count check and clear are not atomic. In a concurrent scenario
  // (multiple threads calling Parse simultaneously), the cache could transiently
  // exceed RegexCacheLimit by a small amount. This is benign — compiled regexes
  // are small and ConcurrentDictionary prevents data corruption.
  private static readonly ConcurrentDictionary<string, Regex> _regexCache =
    new ConcurrentDictionary<string, Regex>(StringComparer.OrdinalIgnoreCase);

  private const int RegexCacheLimit = 32;

  private static Regex GetOrBuildHyperlinkRegex(IReadOnlyList<string> schemes)
  {
    // Build a stable cache key: sorted, lower-cased scheme names joined with '|'.
    string[] sorted = schemes
      .Select(s => s.ToLowerInvariant())
      .OrderBy(s => s)
      .ToArray();
    string cacheKey = string.Join("|", sorted);

    if (_regexCache.TryGetValue(cacheKey, out Regex? cached))
      return cached;

    // Evict all entries if the cache is full to prevent unbounded growth.
    if (_regexCache.Count >= RegexCacheLimit)
      _regexCache.Clear();

    Regex built = BuildHyperlinkRegex(schemes);
    _regexCache[cacheKey] = built;
    return built;
  }

  private static Regex BuildHyperlinkRegex(IReadOnlyList<string> schemes)
  {
    if (schemes.Count == 0)
    {
      // Only mailto: if no ://-style schemes are configured.
      return new Regex(@"mailto:[^\s]+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    }

    string schemeAlternation = string.Join("|", schemes.Select(Regex.Escape));
    return new Regex($@"({schemeAlternation})://\S+|mailto:[^\s]+",
      RegexOptions.Compiled | RegexOptions.IgnoreCase);
  }

  private static readonly Regex BoldItalicRegex =
    new Regex(@"\*\*\*([^*]+)\*\*\*", RegexOptions.Compiled);

  private static readonly Regex BoldRegex =
    new Regex(@"\*\*([^*]+)\*\*", RegexOptions.Compiled);

  private static readonly Regex ItalicRegex =
    new Regex(@"\*([^*]+)\*|_([^_]+)_", RegexOptions.Compiled);

  private static readonly Regex StrikethroughRegex =
    new Regex(@"~~([^~]+)~~", RegexOptions.Compiled);

  private static readonly Regex CodeRegex =
    new Regex(@"`([^`]+)`", RegexOptions.Compiled);

  /// <summary>
  /// Matches a non-empty string that consists entirely of characters outside the
  /// set of ASCII letters, digits, space, and tab. Used to detect decorative
  /// divider content such as <c>===&lt;</c> after quote-prefix stripping.
  /// </summary>
  private static readonly Regex DecorativeDividerRegex =
    new Regex(@"^[^A-Za-z0-9 \t]+$", RegexOptions.Compiled);

  // ─── Public API ──────────────────────────────────────────────────────────

  /// <summary>
  /// Parses the supplied raw text into a <see cref="ParsedDocument"/> according to
  /// the specified <paramref name="options"/>.
  /// </summary>
  /// <param name="rawText">
  /// The raw text to parse. May be empty, and may use any combination of
  /// <c>\r\n</c>, <c>\r</c>, and <c>\n</c> line endings.
  /// </param>
  /// <param name="options">
  /// The <see cref="ParserOptions"/> that control which inline features are detected.
  /// </param>
  /// <returns>
  /// A <see cref="ParsedDocument"/> containing one <see cref="ParsedLine"/> per
  /// line of <paramref name="rawText"/>, plus the original source text.
  /// </returns>
  public static ParsedDocument Parse(string rawText, ParserOptions options)
  {
    string[] rawLines = LineBreakRegex.Split(rawText);
    List<ParsedLine> lines = new List<ParsedLine>(rawLines.Length);

    for (int index = 0; index < rawLines.Length; index++)
    {
      ParsedLine parsedLine = ParseLine(rawLines[index], index, options);
      lines.Add(parsedLine);
    }

    return new ParsedDocument(lines, rawText);
  }

  // ─── Per-line pipeline ────────────────────────────────────────────────────

  private static ParsedLine ParseLine(string line, int originalIndex, ParserOptions options)
  {
    // Stage 1: Blank check
    if (string.IsNullOrWhiteSpace(line))
    {
      return new ParsedLine(LineType.Blank, Array.Empty<TextSpan>(), originalIndex);
    }

    // Stage 2: Preformatted detection
    if (options.DetectPreformatted && line.Length >= 2 && line[0] == ' ' && line[1] != ' ')
    {
      return new ParsedLine(
        LineType.Preformatted,
        [new TextSpan(line[1..], SpanType.PlainText)],
        originalIndex);
    }

    // Stage 3: Quote detection
    LineType lineType = LineType.Normal;
    string processedText = line;
    string? authorInitials = null;

    if (options.DetectQuotes)
    {
      (lineType, processedText, authorInitials) = DetectQuote(
        line,
        detectInitials:             options.DetectInitialsQuoting,
        detectDash:                 options.DetectDashQuoting,
        keepInitials:               options.KeepInitialsInQuoteText,
        initialsDelimiter:          options.InitialsDelimiter,
        emptyIsBlank:               options.EmptyQuoteLineIsBlank,
        detectDecorativeDividers:   options.DetectDecorativeDividers);

      // If DetectQuote returned Blank (empty quoted line with EmptyQuoteLineIsBlank on),
      // return immediately — no further processing is needed.
      if (lineType == LineType.Blank)
        return new ParsedLine(LineType.Blank, Array.Empty<TextSpan>(), originalIndex);
    }

    // Stage 4: Hyperlink detection
    List<TextSpan> spans;

    if (options.DetectHyperlinks)
    {
      spans = DetectHyperlinks(processedText, options.AllowedHyperlinkSchemes);
    }
    else
    {
      spans = [new TextSpan(processedText, SpanType.PlainText)];
    }

    // Stage 5: Markdown inline detection (bold/italic) and independent span detection
    if (options.DetectMarkdownInline || options.DetectStrikethrough || options.DetectCode)
    {
      spans = ApplyMarkdownInline(spans, options);
    }

    // Stage 6: Custom span detectors
    if (options.CustomDetectors.Count > 0)
    {
      spans = ApplyCustomDetectors(spans, options.CustomDetectors);
    }

    // Fallback: if the processed line is empty after stripping, ensure at least one span
    if (spans.Count == 0)
    {
      spans = [new TextSpan(string.Empty, SpanType.PlainText)];
    }

    return new ParsedLine(lineType, spans, originalIndex, authorInitials);
  }

  // ─── Stage 3: Quote detection ─────────────────────────────────────────────

  /// <summary>
  /// Scans <paramref name="line"/> for quote-prefix tokens and returns the
  /// detected <see cref="LineType"/>, the stripped content text, and any
  /// author initials found in the innermost initials token.
  /// </summary>
  /// <remarks>
  /// Token types recognised (applied left-to-right, repeating until no token matches):
  /// <list type="number">
  ///   <item>Optional leading whitespace (space or tab) — always consumed silently.</item>
  ///   <item>
  ///     Optional leading <c>-</c> (when <paramref name="detectDash"/> is
  ///     <see langword="true"/>) — consumed silently; does not contribute to depth.
  ///   </item>
  ///   <item>
  ///     Initials token: one or two alphanumeric characters immediately followed by
  ///     one or more <c>&gt;</c> characters (when <paramref name="detectInitials"/> is
  ///     <see langword="true"/>) — initials captured; each <c>&gt;</c> adds 1 to depth.
  ///   </item>
  ///   <item>
  ///     Bare <c>&gt;</c> sequence: one or more consecutive <c>&gt;</c> characters —
  ///     each <c>&gt;</c> adds 1 to depth.
  ///   </item>
  ///   <item>Optional single space after any <c>&gt;</c> sequence — consumed silently.</item>
  /// </list>
  /// Scanning stops when no token matches at the current position.
  /// </remarks>
  private static (LineType Type, string StrippedText, string? AuthorInitials) DetectQuote(
    string line,
    bool detectInitials,
    bool detectDash,
    bool keepInitials,
    string initialsDelimiter,
    bool emptyIsBlank,
    bool detectDecorativeDividers)
  {
    int depth = 0;
    int position = 0;
    string? lastInitials = null;

    while (position < line.Length)
    {
      int tokenStart = position;

      // Step 1: Consume optional leading whitespace.
      while (position < line.Length && (line[position] == ' ' || line[position] == '\t'))
        position++;

      // Step 2: Consume optional leading dash (dash-prefix quoting).
      if (detectDash && position < line.Length && line[position] == '-')
      {
        position++;
      }

      // Step 3: Try to match an initials token.
      // An initials token is 1-2 alphanumeric chars immediately followed by '>'.
      // There must be no space between the chars and '>'.
      if (detectInitials && position < line.Length)
      {
        // Scan for 1-2 alphanumeric characters directly at the current position.
        // A direct character scan is used instead of a regex to avoid O(n) forward
        // scanning through the rest of the line when no initials token is present.
        int initialsEnd = position;
        while (initialsEnd < line.Length
               && initialsEnd - position < 2
               && char.IsAsciiLetterOrDigit(line[initialsEnd]))
        {
          initialsEnd++;
        }

        if (initialsEnd > position && initialsEnd < line.Length && line[initialsEnd] == '>')
        {
          // Consume the '>' characters that follow the initials.
          int greaterStart = initialsEnd;
          int greaterEnd = greaterStart;
          while (greaterEnd < line.Length && line[greaterEnd] == '>')
            greaterEnd++;

          if (greaterEnd > greaterStart)
          {
            // Valid initials token: consume initials + all '>' characters.
            lastInitials = line[position..initialsEnd];
            depth += greaterEnd - greaterStart;
            position = greaterEnd;

            // Consume optional single space after the '>' sequence.
            if (position < line.Length && line[position] == ' ')
              position++;

            continue; // Restart the outer loop.
          }
        }
      }

      // Step 4: Try to match a bare '>' sequence (no initials prefix).
      // If we consumed a dash in Step 2, a '>' must follow for this to be a
      // quote token; otherwise, roll back the dash and stop scanning.
      if (position < line.Length && line[position] == '>')
      {
        int greaterStart = position;
        while (position < line.Length && line[position] == '>')
          position++;

        depth += position - greaterStart;

        // Consume optional single space after the '>' sequence.
        if (position < line.Length && line[position] == ' ')
          position++;

        continue; // Restart the outer loop.
      }

      // Step 5: No token matched at this position. If we consumed whitespace
      // and/or a dash without finding a '>' or initials token, roll back
      // to tokenStart and stop scanning.
      position = tokenStart;
      break;
    }

    // No quote markers found — return the line unchanged.
    if (depth == 0)
      return (LineType.Normal, line, null);

    string content = line[position..];

    // Decorative divider check: if the content after stripping is non-empty and
    // consists entirely of non-alphanumeric, non-whitespace characters, treat
    // the whole line as normal text.
    if (detectDecorativeDividers
        && content.Length > 0
        && DecorativeDividerRegex.IsMatch(content))
    {
      return (LineType.Normal, line, null);
    }

    // Empty quoted line check.
    if (emptyIsBlank && string.IsNullOrWhiteSpace(content))
      return (LineType.Blank, string.Empty, null);

    // If KeepInitialsInQuoteText is on and we found initials, prepend them.
    if (keepInitials && lastInitials is not null)
      content = $"{lastInitials}{initialsDelimiter} {content}";

    LineType type = depth switch
    {
      1 => LineType.QuoteDepth1,
      2 => LineType.QuoteDepth2,
      _ => LineType.QuoteDepth3,
    };

    return (type, content, lastInitials);
  }

  // ─── Stage 3: Hyperlink detection ─────────────────────────────────────────

  private static List<TextSpan> DetectHyperlinks(string text, IReadOnlyList<string> schemes)
  {
    List<TextSpan> spans = new List<TextSpan>();
    int cursor = 0;
    Regex hyperlinkRegex = GetOrBuildHyperlinkRegex(schemes);

    foreach (Match match in hyperlinkRegex.Matches(text))
    {
      // Emit plain text before the URL
      if (match.Index > cursor)
      {
        spans.Add(new TextSpan(text[cursor..match.Index], SpanType.PlainText));
      }

      // Strip undesirable trailing characters from the URL.
      // KNOWN LIMITATION: stripping trailing ')' may corrupt URLs where ')' is legitimately
      // part of the path (e.g. Wikipedia article titles such as "en.wikipedia.org/wiki/Foo_(bar)").
      // This is rare in BBS messages and is accepted as a known trade-off.
      string url = StripTrailingUrlChars(match.Value);

      spans.Add(new TextSpan(url, SpanType.Hyperlink, url));

      cursor = match.Index + url.Length;
    }

    // Emit any remaining plain text
    if (cursor < text.Length)
    {
      spans.Add(new TextSpan(text[cursor..], SpanType.PlainText));
    }

    // If the whole text produced no spans (e.g. empty string), emit nothing
    return spans;
  }

  /// <summary>
  /// Removes undesirable trailing punctuation characters from a URL string,
  /// using balanced-pair awareness for parentheses and square brackets.
  /// </summary>
  /// <remarks>
  /// <para>
  /// A trailing <c>)</c> is stripped only when the number of <c>)</c>
  /// characters in the URL exceeds the number of <c>(</c> characters -
  /// that is, when the closing parenthesis is unmatched. If the URL
  /// contains a balanced pair such as <c>/wiki/Foo_(bar)</c>, the
  /// trailing <c>)</c> is part of the path and is preserved.
  /// The same logic applies to <c>]</c> and <c>[</c>.
  /// </para>
  /// <para>
  /// Trailing <c>.</c> and <c>,</c> are always stripped unconditionally,
  /// as these characters are never valid at the end of a URL in practice.
  /// </para>
  /// <para>
  /// Open and close counts are computed once before the loop to avoid
  /// O(n²) behaviour from repeated full-string scans per iteration.
  /// The loop itself runs at most <c>url.Length</c> iterations and is
  /// unconditionally bounded.
  /// </para>
  /// </remarks>
  private static string StripTrailingUrlChars(string url)
  {
    int openParen  = Count(url, '(');
    int closeParen = Count(url, ')');
    int openBrack  = Count(url, '[');
    int closeBrack = Count(url, ']');

    while (url.Length > 0)
    {
      char last = url[^1];

      if (last == '.' || last == ',')
      {
        // Always strip trailing full stops and commas.
        url = url[..^1];
        continue;
      }

      if (last == ')')
      {
        // Strip only when the closing paren is unmatched (more ')' than '(').
        if (closeParen > openParen)
        {
          closeParen--;
          url = url[..^1];
          continue;
        }
      }
      else if (last == ']')
      {
        // Strip only when the closing bracket is unmatched (more ']' than '[').
        if (closeBrack > openBrack)
        {
          closeBrack--;
          url = url[..^1];
          continue;
        }
      }

      // Last character is not strippable (or is a balanced closing char).
      break;
    }

    return url;
  }

  /// <summary>
  /// Counts the number of occurrences of <paramref name="ch"/> in
  /// <paramref name="s"/>.
  /// </summary>
  private static int Count(string s, char ch)
  {
    int n = 0;
    foreach (char c in s)
      if (c == ch) n++;
    return n;
  }

  // ─── Stage 4: Markdown inline detection ───────────────────────────────────

  // Per-span length guard. Spans over this length are emitted as plain text
  // without inline markdown detection, as a conservative safety margin against
  // unexpectedly large input. In practice, BBS message lines are well under
  // this limit and the guard will never trigger.
  private const int MarkdownDetectionCharLimit = 4096;

  private static List<TextSpan> ApplyMarkdownInline(List<TextSpan> spans, ParserOptions options)
  {
    List<TextSpan> result = new List<TextSpan>(spans.Count);

    foreach (TextSpan span in spans)
    {
      if (span.Type != SpanType.PlainText || span.Text.Length > MarkdownDetectionCharLimit)
      {
        Debug.WriteLineIf(span.Text.Length > MarkdownDetectionCharLimit,
          $"[RichTextViewer] Markdown detection skipped for span of length {span.Text.Length} " +
          $"(limit: {MarkdownDetectionCharLimit}).");

        // Never modify hyperlink or already-styled spans.
        result.Add(span);
        continue;
      }

      IReadOnlyList<TextSpan> processed = ApplyMarkdownToText(span.Text, options);
      result.AddRange(processed);
    }

    return result;
  }

  /// <summary>
  /// Applies enabled inline patterns to a plain-text string. The bold/italic chain is
  /// entered only when <see cref="ParserOptions.DetectMarkdownInline"/> is enabled.
  /// Strikethrough and code are controlled by their own independent flags.
  /// </summary>
  private static IReadOnlyList<TextSpan> ApplyMarkdownToText(string text, ParserOptions options)
  {
    List<TextSpan> result = new List<TextSpan>();

    if (options.DetectMarkdownInline)
    {
      // Entry point: BoldItalic is highest priority; chain delegates downward.
      SplitByPattern(text, BoldItalicRegex, SpanType.BoldItalic, result, options);
    }
    else if (options.DetectStrikethrough)
    {
      SplitByPattern(text, StrikethroughRegex, SpanType.Strikethrough, result, options);
    }
    else if (options.DetectCode)
    {
      SplitByPattern(text, CodeRegex, SpanType.Code, result, options);
    }
    else
    {
      Debug.Assert(false,
        "[RichTextViewer] ApplyMarkdownToText called with all detection flags false. " +
        "Precondition: at least one of DetectMarkdownInline, DetectStrikethrough, " +
        "or DetectCode must be true.");
    }

    return result;
  }

  private static void SplitByPattern(
    string text,
    Regex pattern,
    SpanType matchedType,
    List<TextSpan> output,
    ParserOptions options)
  {
    MatchCollection matches = pattern.Matches(text);

    if (matches.Count == 0)
    {
      // No matches at this priority level — delegate to the next pattern in the chain
      ProcessWithNextPattern(matchedType, text, output, options);
      return;
    }

    int cursor = 0;

    foreach (Match match in matches)
    {
      // Text before the match — pass to next-priority pattern
      if (match.Index > cursor)
      {
        string before = text[cursor..match.Index];
        ProcessWithNextPattern(matchedType, before, output, options);
      }

      // The captured inner content (group 1 or group 2 for alternatives like *...* | _..._)
      string innerText = match.Groups[1].Success
        ? match.Groups[1].Value
        : match.Groups[2].Value;

      output.Add(new TextSpan(innerText, matchedType));

      cursor = match.Index + match.Length;
    }

    // Remaining text after the last match
    if (cursor < text.Length)
    {
      string remaining = text[cursor..];
      ProcessWithNextPattern(matchedType, remaining, output, options);
    }
  }

  /// <summary>
  /// Delegates <paramref name="text"/> to the next pattern in the inline priority chain,
  /// determined by the current <paramref name="currentType"/>.
  /// Bold/italic are only in the chain when <see cref="ParserOptions.DetectMarkdownInline"/>
  /// is enabled. Strikethrough and code are checked via their own independent flags.
  /// </summary>
  private static void ProcessWithNextPattern(
    SpanType currentType,
    string text,
    List<TextSpan> output,
    ParserOptions options)
  {
    if (currentType == SpanType.BoldItalic)
    {
      // After BoldItalic pass, apply Bold
      SplitByPattern(text, BoldRegex, SpanType.Bold, output, options);
    }
    else if (currentType == SpanType.Bold)
    {
      // After Bold pass, apply Italic
      SplitByPattern(text, ItalicRegex, SpanType.Italic, output, options);
    }
    else if (currentType == SpanType.Italic)
    {
      // After Italic pass (or when bold/italic chain ends), try Strikethrough then Code
      if (options.DetectStrikethrough)
        SplitByPattern(text, StrikethroughRegex, SpanType.Strikethrough, output, options);
      else if (options.DetectCode)
        SplitByPattern(text, CodeRegex, SpanType.Code, output, options);
      else if (text.Length > 0)
        output.Add(new TextSpan(text, SpanType.PlainText));
    }
    else if (currentType == SpanType.Strikethrough)
    {
      // After Strikethrough pass, try Code
      if (options.DetectCode)
        SplitByPattern(text, CodeRegex, SpanType.Code, output, options);
      else if (text.Length > 0)
        output.Add(new TextSpan(text, SpanType.PlainText));
    }
    else
    {
      // Code or final pass — emit as plain text (suppress empty spans)
      if (text.Length > 0)
      {
        output.Add(new TextSpan(text, SpanType.PlainText));
      }
    }
  }

  // ─── Stage 6: Custom span detectors ──────────────────────────────────────

  /// <summary>
  /// Applies each registered <see cref="ISpanDetector"/> in registration order to every
  /// <see cref="SpanType.PlainText"/> span in <paramref name="spans"/>.
  /// Non-PlainText spans (hyperlinks, bold, italic, etc.) are passed through unchanged.
  /// Each detector receives only the text of a single PlainText span; its returned list
  /// replaces that span in the output. If a detector returns an empty list for a span,
  /// that span is dropped.
  /// </summary>
  private static List<TextSpan> ApplyCustomDetectors(
    List<TextSpan> spans,
    IReadOnlyList<ISpanDetector> detectors)
  {
    List<TextSpan> result = new List<TextSpan>(spans.Count);

    foreach (TextSpan span in spans)
    {
      if (span.Type != SpanType.PlainText)
      {
        result.Add(span);
        continue;
      }

      // Run the span text through each detector in registration order.
      // The output of each detector becomes the input to the next,
      // but only PlainText spans from the previous pass are eligible.
      List<TextSpan> current = [span];

      foreach (ISpanDetector detector in detectors)
      {
        List<TextSpan> next = new List<TextSpan>(current.Count);
        foreach (TextSpan s in current)
        {
          if (s.Type != SpanType.PlainText)
          {
            next.Add(s);
            continue;
          }

          IReadOnlyList<TextSpan> detected = detector.Detect(s.Text);
          if (detected.Count > 0)
            next.AddRange(detected);
          else
            next.Add(s); // detector returned nothing — keep original span
        }
        current = next;
      }

      result.AddRange(current);
    }

    return result;
  }
}
