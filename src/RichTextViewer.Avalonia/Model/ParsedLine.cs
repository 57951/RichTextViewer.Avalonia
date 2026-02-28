namespace RichTextViewer.Avalonia.Model;

/// <summary>
/// Represents an immutable, fully-parsed line of text, including its structural
/// type, the ordered collection of inline spans, its zero-based position in
/// the original source text, and the author initials extracted from the quote
/// marker (if any).
/// </summary>
/// <param name="Type">The structural classification of this line.</param>
/// <param name="Spans">
/// The ordered, read-only list of inline <see cref="TextSpan"/> segments that
/// compose the visible content of this line.
/// </param>
/// <param name="OriginalIndex">
/// The zero-based index of this line in the original, unsplit source text.
/// </param>
/// <param name="AuthorInitials">
/// The author initials extracted from the innermost initials-style quote marker on
/// this line (e.g. <c>"AG"</c> from <c>AG&gt;</c>), or <see langword="null"/> if
/// no initials-style marker was detected. Only populated when
/// <see cref="Parsing.ParserOptions.DetectInitialsQuoting"/> is enabled.
/// When multiple initials tokens are present on one line, this contains the
/// initials from the innermost (last) token.
/// </param>
public sealed record ParsedLine(
  LineType Type,
  IReadOnlyList<TextSpan> Spans,
  int OriginalIndex,
  string? AuthorInitials = null);
