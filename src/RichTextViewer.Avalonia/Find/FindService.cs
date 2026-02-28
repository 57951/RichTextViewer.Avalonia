using RichTextViewer.Avalonia.Model;

namespace RichTextViewer.Avalonia.Find;

/// <summary>
/// Provides functionality for locating all occurrences of a search term within
/// a <see cref="ParsedDocument"/>, returning structured match descriptors that
/// the renderer uses to split runs for highlight display.
/// </summary>
public static class FindService
{
  /// <summary>
  /// Searches every non-hyperlink span in every line of <paramref name="document"/> for all
  /// occurrences of <paramref name="term"/> and returns an ordered list of
  /// <see cref="FindMatch"/> descriptors.
  /// </summary>
  /// <remarks>
  /// <para>
  /// <see cref="Model.SpanType.Hyperlink"/> spans are intentionally excluded from the search.
  /// The renderer never splits a hyperlink run for highlight display, so a
  /// <see cref="FindMatch"/> pointing into one cannot be acted upon. Enforcing the
  /// exclusion here means neither callers nor the renderer have to special-case it.
  /// </para>
  /// <para>
  /// Each <see cref="TextSpan"/> is searched independently. A search term that straddles
  /// two adjacent spans — for example, a term whose characters cross a bold/italic boundary
  /// introduced by inline markdown parsing — will not be matched. Hyperlink spans are never
  /// searched regardless of this setting.
  /// </para>
  /// </remarks>
  /// <param name="document">The parsed document to search.</param>
  /// <param name="term">The text to search for. Returns an empty list when null or empty.</param>
  /// <param name="caseSensitive">
  /// <see langword="true"/> to perform an exact case match;
  /// <see langword="false"/> to match regardless of letter case.
  /// </param>
  /// <returns>
  /// A read-only list of <see cref="FindMatch"/> records ordered by line index,
  /// then span index, then character offset. Never returns <see langword="null"/>.
  /// Every returned match is guaranteed to point to a non-<see cref="Model.SpanType.Hyperlink"/> span.
  /// </returns>
  public static IReadOnlyList<FindMatch> FindAll(
    ParsedDocument document,
    string term,
    bool caseSensitive)
  {
    if (string.IsNullOrEmpty(term))
      return Array.Empty<FindMatch>();

    StringComparison comparison = caseSensitive
      ? StringComparison.Ordinal
      : StringComparison.OrdinalIgnoreCase;

    List<FindMatch> matches = new();

    for (int lineIndex = 0; lineIndex < document.Lines.Count; lineIndex++)
    {
      ParsedLine line = document.Lines[lineIndex];

      for (int spanIndex = 0; spanIndex < line.Spans.Count; spanIndex++)
      {
        TextSpan span = line.Spans[spanIndex];

        // Hyperlink spans are excluded: the renderer never splits a hyperlink
        // run for highlight display, so a FindMatch pointing into one cannot
        // be rendered. Enforcing the exclusion here means neither the renderer
        // nor any other caller has to special-case it.
        if (span.Type == SpanType.Hyperlink)
          continue;
        
        // Preformatted spans are also excluded: they are rendered as a single
        // unbreakable run with their own line returns, so a FindMatch pointing
        // into one also cannot be rendered.
        if (line.Type == LineType.Preformatted)
          continue;

        string text = span.Text;
        int searchFrom = 0;

        while (searchFrom < text.Length)
        {
          int offset = text.IndexOf(term, searchFrom, comparison);

          if (offset < 0)
            break;

          matches.Add(new FindMatch(lineIndex, spanIndex, offset, term.Length));
          searchFrom = offset + term.Length;
        }
      }
    }

    return matches;
  }
}
