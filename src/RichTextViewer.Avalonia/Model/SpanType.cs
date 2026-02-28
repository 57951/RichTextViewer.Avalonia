namespace RichTextViewer.Avalonia.Model;

/// <summary>
/// Describes the visual and semantic type of an inline text span within a parsed line.
/// </summary>
public enum SpanType
{
  /// <summary>Plain, unstyled text.</summary>
  PlainText,

  /// <summary>A clickable hyperlink (HTTP, HTTPS, or FTP).</summary>
  Hyperlink,

  /// <summary>Bold-weighted text, derived from <c>**text**</c> markdown syntax.</summary>
  Bold,

  /// <summary>Italicised text, derived from <c>*text*</c> or <c>_text_</c> markdown syntax.</summary>
  Italic,

  /// <summary>Text that is both bold and italic, derived from <c>***text***</c> markdown syntax.</summary>
  BoldItalic,

  /// <summary>Strikethrough text, derived from <c>~~text~~</c> markdown syntax.</summary>
  Strikethrough,

  /// <summary>
  /// Inline code, derived from <c>`code`</c> markdown syntax.
  /// Rendered in a monospace font with an optional background tint.
  /// </summary>
  Code,
}
