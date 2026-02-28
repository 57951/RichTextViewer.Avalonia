namespace RichTextViewer.Avalonia.Model;

/// <summary>
/// Represents an immutable inline segment of text within a <see cref="ParsedLine"/>,
/// carrying its display text, semantic type, and an optional hyperlink URL.
/// </summary>
/// <param name="Text">The display text content of this span.</param>
/// <param name="Type">The semantic type that determines how this span is rendered.</param>
/// <param name="Url">
/// The resolved URL for <see cref="SpanType.Hyperlink"/> spans; <see langword="null"/> otherwise.
/// </param>
public sealed record TextSpan(
  string Text,
  SpanType Type,
  string? Url = null);
