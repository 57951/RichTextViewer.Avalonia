namespace RichTextViewer.Avalonia.Find;

/// <summary>
/// Represents a single occurrence of a search term within a parsed document.
/// All indices are zero-based.
/// </summary>
/// <param name="LineIndex">
/// The zero-based index of the <see cref="Model.ParsedLine"/> containing the match.
/// </param>
/// <param name="SpanIndex">
/// The zero-based index of the <see cref="Model.TextSpan"/> within the line that contains the match.
/// </param>
/// <param name="CharOffset">
/// The zero-based character offset within <see cref="Model.TextSpan.Text"/> at which the match begins.
/// </param>
/// <param name="Length">
/// The number of characters in the matched text.
/// </param>
public sealed record FindMatch(
  int LineIndex,
  int SpanIndex,
  int CharOffset,
  int Length);
