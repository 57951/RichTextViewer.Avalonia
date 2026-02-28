namespace RichTextViewer.Avalonia.Model;

/// <summary>
/// Classifies the structural role of a parsed line, used to determine
/// quote-bar rendering depth and blank-line spacing.
/// </summary>
public enum LineType
{
  /// <summary>An ordinary, unquoted line of text.</summary>
  Normal,

  /// <summary>A line quoted at a depth of one <c>&gt;</c> character.</summary>
  QuoteDepth1,

  /// <summary>A line quoted at a depth of two <c>&gt;</c> characters.</summary>
  QuoteDepth2,

  /// <summary>A line quoted at a depth of three or more <c>&gt;</c> characters.</summary>
  QuoteDepth3,

  /// <summary>An empty or whitespace-only line, rendered as a fixed-height spacer.</summary>
  Blank,

  /// <summary>
  /// A preformatted line. In Gopher convention, lines beginning with a single leading
  /// space are preformatted. Rendered in a monospace font without inline markdown
  /// processing.
  /// </summary>
  Preformatted,
}
