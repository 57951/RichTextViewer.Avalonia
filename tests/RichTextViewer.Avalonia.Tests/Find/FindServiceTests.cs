using RichTextViewer.Avalonia.Find;
using RichTextViewer.Avalonia.Model;
using RichTextViewer.Avalonia.Parsing;
using Xunit;

namespace RichTextViewer.Avalonia.Tests.Find;

/// <summary>
/// Unit tests for <see cref="FindService.FindAll"/>.
/// </summary>
public sealed class FindServiceTests
{
  // ─── Helpers ──────────────────────────────────────────────────────────────

  /// <summary>Builds a single-line document with one plain-text span.</summary>
  private static ParsedDocument SingleLineDocument(string text)
  {
    List<TextSpan> spans = new() { new TextSpan(text, SpanType.PlainText) };
    List<ParsedLine> lines = new() { new ParsedLine(LineType.Normal, spans, 0) };
    return new ParsedDocument(lines, text);
  }

  /// <summary>Builds a document from raw text using the real parser.</summary>
  private static ParsedDocument ParseDocument(string rawText)
    => TextParser.Parse(rawText, ParserOptions.Default);

  // ─── Null / empty term ────────────────────────────────────────────────────

  [Fact]
  public void FindAll_EmptyTerm_ReturnsEmptyList()
  {
    ParsedDocument doc = SingleLineDocument("hello world");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, string.Empty, caseSensitive: false);
    Assert.Empty(result);
  }

  [Fact]
  public void FindAll_NullTerm_ReturnsEmptyList()
  {
    ParsedDocument doc = SingleLineDocument("hello world");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, null!, caseSensitive: false);
    Assert.Empty(result);
  }

  // ─── No matches ───────────────────────────────────────────────────────────

  [Fact]
  public void FindAll_TermNotPresent_ReturnsEmptyList()
  {
    ParsedDocument doc = SingleLineDocument("hello world");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "xyz", caseSensitive: false);
    Assert.Empty(result);
  }

  // ─── Single match ─────────────────────────────────────────────────────────

  [Fact]
  public void FindAll_SingleMatch_ReturnsCorrectDescriptor()
  {
    ParsedDocument doc = SingleLineDocument("say hello please");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "hello", caseSensitive: true);

    FindMatch match = Assert.Single(result);
    Assert.Equal(0, match.LineIndex);
    Assert.Equal(0, match.SpanIndex);
    Assert.Equal(4, match.CharOffset);
    Assert.Equal(5, match.Length);
  }

  [Fact]
  public void FindAll_MatchAtStartOfSpan_ReturnsOffsetZero()
  {
    ParsedDocument doc = SingleLineDocument("hello world");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "hello", caseSensitive: true);

    FindMatch match = Assert.Single(result);
    Assert.Equal(0, match.CharOffset);
  }

  [Fact]
  public void FindAll_MatchAtEndOfSpan_ReturnsCorrectOffset()
  {
    ParsedDocument doc = SingleLineDocument("say hello");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "hello", caseSensitive: true);

    FindMatch match = Assert.Single(result);
    Assert.Equal(4, match.CharOffset);
    Assert.Equal(5, match.Length);
  }

  // ─── Multiple matches in a single span ────────────────────────────────────

  [Fact]
  public void FindAll_MultipleMatchesInOneSpan_ReturnsAllMatches()
  {
    ParsedDocument doc = SingleLineDocument("abc abc abc");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "abc", caseSensitive: true);

    Assert.Equal(3, result.Count);
    Assert.Equal(0, result[0].CharOffset);
    Assert.Equal(4, result[1].CharOffset);
    Assert.Equal(8, result[2].CharOffset);
  }

  [Fact]
  public void FindAll_OverlappingTerms_DoesNotDoubleCount()
  {
    // "aaa" searched for "aa" should find at offset 0 only (non-overlapping)
    ParsedDocument doc = SingleLineDocument("aaa");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "aa", caseSensitive: true);

    Assert.Single(result);
    Assert.Equal(0, result[0].CharOffset);
  }

  // ─── Case sensitivity ─────────────────────────────────────────────────────

  [Fact]
  public void FindAll_CaseInsensitive_MatchesDifferentCase()
  {
    ParsedDocument doc = SingleLineDocument("Hello HELLO hello");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "hello", caseSensitive: false);

    Assert.Equal(3, result.Count);
  }

  [Fact]
  public void FindAll_CaseSensitive_DoesNotMatchDifferentCase()
  {
    ParsedDocument doc = SingleLineDocument("Hello HELLO hello");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "hello", caseSensitive: true);

    FindMatch match = Assert.Single(result);
    Assert.Equal(12, match.CharOffset);
  }

  // ─── Matches across multiple lines ────────────────────────────────────────

  [Fact]
  public void FindAll_MatchesAcrossMultipleLines_ReturnsCorrectLineIndices()
  {
    ParsedDocument doc = ParseDocument("find this\nnothing here\nfind this too");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "find", caseSensitive: true);

    Assert.Equal(2, result.Count);
    Assert.Equal(0, result[0].LineIndex);
    Assert.Equal(2, result[1].LineIndex);
  }

  [Fact]
  public void FindAll_MatchOnSecondLine_ReturnsLineIndexOne()
  {
    ParsedDocument doc = ParseDocument("first line\nsecond line");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "second", caseSensitive: true);

    FindMatch match = Assert.Single(result);
    Assert.Equal(1, match.LineIndex);
    Assert.Equal(0, match.CharOffset);
  }

  // ─── Span index precision ─────────────────────────────────────────────────

  [Fact]
  public void FindAll_TermInSecondSpan_ReturnsSpanIndexOne()
  {
    // Build a two-span line: "before " (plain) + "target" (bold)
    List<TextSpan> spans = new()
    {
      new TextSpan("before ", SpanType.PlainText),
      new TextSpan("target", SpanType.Bold),
    };
    List<ParsedLine> lines = new() { new ParsedLine(LineType.Normal, spans, 0) };
    ParsedDocument doc = new(lines, "before target");

    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "target", caseSensitive: true);

    FindMatch match = Assert.Single(result);
    Assert.Equal(0, match.LineIndex);
    Assert.Equal(1, match.SpanIndex);
    Assert.Equal(0, match.CharOffset);
    Assert.Equal(6, match.Length);
  }

  [Fact]
  public void FindAll_TermInsideHyperlinkSpan_IsNotReturned()
  {
    // "example" exists only inside the Hyperlink span — FindService must not
    // return it because the renderer cannot split hyperlink runs for highlighting.
    List<TextSpan> spans = new()
    {
      new TextSpan("Visit ", SpanType.PlainText),
      new TextSpan("https://example.com", SpanType.Hyperlink, "https://example.com"),
    };
    List<ParsedLine> lines = new() { new ParsedLine(LineType.Normal, spans, 0) };
    ParsedDocument doc = new(lines, "Visit https://example.com");

    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "example", caseSensitive: true);

    Assert.Empty(result);
  }

  [Fact]
  public void FindAll_TermInPlainSpanAdjacentToHyperlinkSpan_IsReturned()
  {
    // The Hyperlink span is skipped but the surrounding PlainText spans must
    // still be searched normally.
    IReadOnlyList<TextSpan> spans = new List<TextSpan>
    {
      new TextSpan("Visit ", SpanType.PlainText),
      new TextSpan("https://example.com", SpanType.Hyperlink, "https://example.com"),
      new TextSpan(" today", SpanType.PlainText),
    };
    List<ParsedLine> lines = new() { new ParsedLine(LineType.Normal, spans, 0) };
    ParsedDocument doc = new(lines, "Visit https://example.com today");

    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "today", caseSensitive: true);

    FindMatch match = Assert.Single(result);
    Assert.Equal(2, match.SpanIndex);
    Assert.Equal(1, match.CharOffset); // " today" — 't' is at index 1
  }

  [Fact]
  public void FindAll_NoResultEverPointsToHyperlinkSpan()
  {
    // Property-style assertion: regardless of term, SpanIndex must never
    // refer to a Hyperlink span.
    IReadOnlyList<TextSpan> spans = new List<TextSpan>
    {
      new TextSpan("prefix ", SpanType.PlainText),
      new TextSpan("https://a.example.com/page", SpanType.Hyperlink, "https://a.example.com/page"),
      new TextSpan(" suffix", SpanType.PlainText),
    };
    List<ParsedLine> lines = new() { new ParsedLine(LineType.Normal, spans, 0) };
    ParsedDocument doc = new(lines, "prefix https://a.example.com/page suffix");

    // Search for a term that appears in both the plain spans and the URL
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "e", caseSensitive: true);

    foreach (FindMatch m in result)
      Assert.NotEqual(SpanType.Hyperlink, doc.Lines[m.LineIndex].Spans[m.SpanIndex].Type);
  }

  // ─── Match length ─────────────────────────────────────────────────────────

  [Fact]
  public void FindAll_MatchLength_EqualsTermLength()
  {
    ParsedDocument doc = SingleLineDocument("abcdefgh");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "cdef", caseSensitive: true);

    FindMatch match = Assert.Single(result);
    Assert.Equal(4, match.Length);
  }

  // ─── Blank lines ─────────────────────────────────────────────────────────

  [Fact]
  public void FindAll_BlankLine_ProducesNoMatches()
  {
    ParsedDocument doc = ParseDocument(string.Empty);
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "any", caseSensitive: false);
    Assert.Empty(result);
  }

  // ─── Order guarantee ─────────────────────────────────────────────────────

  [Fact]
  public void FindAll_ResultsOrderedByLineThenSpanThenOffset()
  {
    ParsedDocument doc = ParseDocument("cat dog cat\ncat");
    IReadOnlyList<FindMatch> result = FindService.FindAll(doc, "cat", caseSensitive: true);

    Assert.Equal(3, result.Count);
    Assert.Equal(0, result[0].LineIndex);
    Assert.Equal(0, result[0].CharOffset);
    Assert.Equal(0, result[1].LineIndex);
    Assert.Equal(8, result[1].CharOffset);
    Assert.Equal(1, result[2].LineIndex);
    Assert.Equal(0, result[2].CharOffset);
  }
}
