using RichTextViewer.Avalonia.Model;
using RichTextViewer.Avalonia.Parsing;
using Xunit;

namespace RichTextViewer.Avalonia.Tests.Parsing;

/// <summary>
/// Unit tests for <see cref="TextParser.Parse"/>.
/// </summary>
public sealed class TextParserTests
{
  // ─── Helpers ──────────────────────────────────────────────────────────────

  private static ParsedDocument Parse(string text, ParserOptions? options = null)
    => TextParser.Parse(text, options ?? ParserOptions.Default);

  // ─── Line splitting ───────────────────────────────────────────────────────

  [Fact]
  public void Parse_CrLfLineEndings_SplitsCorrectly()
  {
    ParsedDocument doc = Parse("line1\r\nline2");
    Assert.Equal(2, doc.Lines.Count);
    Assert.Equal("line1", doc.Lines[0].Spans[0].Text);
    Assert.Equal("line2", doc.Lines[1].Spans[0].Text);
  }

  [Fact]
  public void Parse_CrLineEndings_SplitsCorrectly()
  {
    ParsedDocument doc = Parse("line1\rline2");
    Assert.Equal(2, doc.Lines.Count);
    Assert.Equal("line1", doc.Lines[0].Spans[0].Text);
    Assert.Equal("line2", doc.Lines[1].Spans[0].Text);
  }

  [Fact]
  public void Parse_LfLineEndings_SplitsCorrectly()
  {
    ParsedDocument doc = Parse("line1\nline2");
    Assert.Equal(2, doc.Lines.Count);
    Assert.Equal("line1", doc.Lines[0].Spans[0].Text);
    Assert.Equal("line2", doc.Lines[1].Spans[0].Text);
  }

  [Fact]
  public void Parse_MixedLineEndings_SplitsCorrectly()
  {
    ParsedDocument doc = Parse("a\r\nb\rc\nd");
    Assert.Equal(4, doc.Lines.Count);
  }

  [Fact]
  public void Parse_EmptyInput_ProducesSingleBlankLine()
  {
    ParsedDocument doc = Parse(string.Empty);
    Assert.Single(doc.Lines);
    Assert.Equal(LineType.Blank, doc.Lines[0].Type);
  }

  [Fact]
  public void Parse_RawText_PreservedExactly()
  {
    string raw = "hello\nworld";
    ParsedDocument doc = Parse(raw);
    Assert.Equal(raw, doc.RawText);
  }

  // ─── Blank lines ──────────────────────────────────────────────────────────

  [Theory]
  [InlineData("")]
  [InlineData(" ")]
  [InlineData("   ")]
  [InlineData("\t")]
  public void Parse_WhitespaceOnlyLine_IsBlank(string whitespace)
  {
    ParsedDocument doc = Parse(whitespace);
    ParsedLine line = doc.Lines[0];
    Assert.Equal(LineType.Blank, line.Type);
    Assert.Empty(line.Spans);
  }

  // ─── Quote detection ──────────────────────────────────────────────────────

  [Fact]
  public void Parse_SingleQuotePrefix_IsDepth1()
  {
    ParsedDocument doc = Parse("> hello");
    Assert.Equal(LineType.QuoteDepth1, doc.Lines[0].Type);
  }

  [Fact]
  public void Parse_DoubleQuotePrefix_IsDepth2()
  {
    ParsedDocument doc = Parse("> > hello");
    Assert.Equal(LineType.QuoteDepth2, doc.Lines[0].Type);
  }

  [Fact]
  public void Parse_TripleQuotePrefix_IsDepth3()
  {
    ParsedDocument doc = Parse("> > > hello");
    Assert.Equal(LineType.QuoteDepth3, doc.Lines[0].Type);
  }

  [Fact]
  public void Parse_QuadrupleQuotePrefix_CappedAtDepth3()
  {
    ParsedDocument doc = Parse("> > > > hello");
    Assert.Equal(LineType.QuoteDepth3, doc.Lines[0].Type);
  }

  [Fact]
  public void Parse_QuotePrefix_StrippedFromContent()
  {
    ParsedDocument doc = Parse("> hello world");
    TextSpan span = doc.Lines[0].Spans[0];
    Assert.Equal("hello world", span.Text);
  }

  [Fact]
  public void Parse_DetectQuotes_Disabled_LeavesLinePlain()
  {
    ParserOptions options = new ParserOptions { DetectQuotes = false };
    ParsedDocument doc = TextParser.Parse("> hello", options);
    Assert.Equal(LineType.Normal, doc.Lines[0].Type);
    Assert.Equal("> hello", doc.Lines[0].Spans[0].Text);
  }

  [Fact]
  public void Parse_DoubleQuotePrefix_ProducesDepth2()
  {
    ParsedDocument doc = TextParser.Parse(
        ">> This is a double-quoted line at depth two.",
        new ParserOptions
        {
          DetectQuotes = true,
          DetectHyperlinks = false,
          DetectMarkdownInline = false
        });

    Assert.Equal(LineType.QuoteDepth2, doc.Lines[0].Type);
  }

  // ─── Hyperlink detection ──────────────────────────────────────────────────

  [Fact]
  public void Parse_SingleHttpUrl_EmittedAsHyperlinkSpan()
  {
    ParsedDocument doc = Parse("visit https://example.com today");
    ParsedLine line = doc.Lines[0];
    Assert.True(line.Spans.Count >= 1);
    TextSpan? link = line.Spans.FirstOrDefault(s => s.Type == SpanType.Hyperlink);
    Assert.NotNull(link);
    Assert.Equal("https://example.com", link!.Url);
  }

  [Fact]
  public void Parse_TwoUrlsInOneLine_BothEmittedAsHyperlinkSpans()
  {
    ParsedDocument doc = Parse("https://one.com and https://two.com");
    ParsedLine line = doc.Lines[0];
    IReadOnlyList<TextSpan> links = line.Spans.Where(s => s.Type == SpanType.Hyperlink).ToList();
    Assert.Equal(2, links.Count);
  }

  [Fact]
  public void Parse_UrlOnlyLine_NoFlankingEmptyPlainTextSpans()
  {
    ParsedDocument doc = Parse("https://example.com");
    ParsedLine line = doc.Lines[0];
    // Exactly one span, which is the hyperlink — no empty PlainText spans
    Assert.Single(line.Spans);
    Assert.Equal(SpanType.Hyperlink, line.Spans[0].Type);
  }

  [Theory]
  [InlineData("https://example.com.", "https://example.com")]
  [InlineData("https://example.com,", "https://example.com")]
  [InlineData("(https://example.com)", "https://example.com")]
  [InlineData("[https://example.com]", "https://example.com")]
  public void Parse_TrailingPunctuationStrippedFromUrl(string input, string expectedUrl)
  {
    ParsedDocument doc = Parse(input);
    TextSpan? link = doc.Lines[0].Spans.FirstOrDefault(s => s.Type == SpanType.Hyperlink);
    Assert.NotNull(link);
    Assert.Equal(expectedUrl, link!.Url);
  }

  [Theory]
  [InlineData(
    "http://en.wikipedia.org/wiki/C_(programming_language)",
    "http://en.wikipedia.org/wiki/C_(programming_language)")]
  [InlineData(
    "http://en.wikipedia.org/wiki/Foo_(bar).",
    "http://en.wikipedia.org/wiki/Foo_(bar)")]
  [InlineData(
    "http://example.com/items/[0]",
    "http://example.com/items/[0]")]
  [InlineData(
    "http://example.com/items/[0],",
    "http://example.com/items/[0]")]
  [InlineData(
    "http://example.com/path(",
    "http://example.com/path(")]
  [InlineData(
    "https://example.com/path)",
    "https://example.com/path")]
  [InlineData(
    "https://example.com/path))",
    "https://example.com/path")]
  [InlineData(
    "https://example.com/path(a))",
    "https://example.com/path(a)")]
  [InlineData(
    "https://example.com/path.",
    "https://example.com/path")]
  [InlineData(
    "https://example.com/path,",
    "https://example.com/path")]
  [InlineData(
    "https://example.com/path.,",
    "https://example.com/path")]
  [InlineData(
    "https://example.com",
    "https://example.com")]
  public void Parse_BalancedPairAwareStripping_UrlPreservedOrStrippedCorrectly(
    string input,
    string expectedUrl)
  {
    ParsedDocument doc = Parse(input);
    TextSpan? link = doc.Lines[0].Spans.FirstOrDefault(s => s.Type == SpanType.Hyperlink);
    Assert.NotNull(link);
    Assert.Equal(expectedUrl, link!.Url);
  }

  [Fact]
  public void Parse_DegenerateUrl_NoSchemeBody_DoesNotThrow()
  {
    // "https://" matches no hyperlink (regex requires \S+ after ://), so no
    // hyperlink span is produced. Verifies that the parser does not crash.
    ParsedDocument doc = Parse("https://");
    Assert.DoesNotContain(doc.Lines[0].Spans, s => s.Type == SpanType.Hyperlink);
  }

  [Fact]
  public void Parse_EmptyString_DoesNotThrow()
  {
    // An empty input produces a single blank line. Verifies no crash occurs.
    ParsedDocument doc = Parse(string.Empty);
    Assert.Single(doc.Lines);
    Assert.Equal(LineType.Blank, doc.Lines[0].Type);
  }

  [Fact]
  public void Parse_FtpUrl_DetectedAsHyperlink()
  {
    ParsedDocument doc = Parse("ftp://files.example.com/resource");
    TextSpan? link = doc.Lines[0].Spans.FirstOrDefault(s => s.Type == SpanType.Hyperlink);
    Assert.NotNull(link);
    Assert.StartsWith("ftp://", link!.Url);
  }

  [Fact]
  public void Parse_DetectHyperlinks_Disabled_NoHyperlinkSpans()
  {
    ParserOptions options = new ParserOptions { DetectHyperlinks = false };
    ParsedDocument doc = TextParser.Parse("visit https://example.com today", options);
    Assert.DoesNotContain(doc.Lines[0].Spans, s => s.Type == SpanType.Hyperlink);
  }

  [Fact]
  public void Parse_UrlInsideLongerText_SurroundingTextIsPlainText()
  {
    ParsedDocument doc = Parse("see https://example.com for details");
    ParsedLine line = doc.Lines[0];
    Assert.Equal(SpanType.PlainText, line.Spans[0].Type);
    Assert.Equal("see ", line.Spans[0].Text);
    Assert.Equal(SpanType.Hyperlink, line.Spans[1].Type);
    Assert.Equal(SpanType.PlainText, line.Spans[2].Type);
    Assert.Equal(" for details", line.Spans[2].Text);
  }

  // ─── Markdown inline ──────────────────────────────────────────────────────

  [Fact]
  public void Parse_BoldAndItalic_ProducesCorrectSpanTypes()
  {
    ParsedDocument doc = TextParser.Parse(
        "This line has **bold** and *italic* text.",
    new ParserOptions
    {
      DetectHyperlinks = false,
      DetectMarkdownInline = true,
      DetectQuotes = false
    });

    IReadOnlyList<TextSpan>? spans = doc.Lines[0].Spans;
    Assert.Contains(spans, s => s.Type == SpanType.Bold && s.Text == "bold");
    Assert.Contains(spans, s => s.Type == SpanType.Italic && s.Text == "italic");
  }

  [Fact]
  public void Parse_BoldMarkdown_EmittedAsBoldSpan()
  {
    ParsedDocument doc = Parse("hello **world** today");
    TextSpan? bold = doc.Lines[0].Spans.FirstOrDefault(s => s.Type == SpanType.Bold);
    Assert.NotNull(bold);
    Assert.Equal("world", bold!.Text);
  }

  [Fact]
  public void Parse_ItalicAsteriskMarkdown_EmittedAsItalicSpan()
  {
    ParsedDocument doc = Parse("hello *world* today");
    TextSpan? italic = doc.Lines[0].Spans.FirstOrDefault(s => s.Type == SpanType.Italic);
    Assert.NotNull(italic);
    Assert.Equal("world", italic!.Text);
  }

  [Fact]
  public void Parse_ItalicUnderscoreMarkdown_EmittedAsItalicSpan()
  {
    ParsedDocument doc = Parse("hello _world_ today");
    TextSpan? italic = doc.Lines[0].Spans.FirstOrDefault(s => s.Type == SpanType.Italic);
    Assert.NotNull(italic);
    Assert.Equal("world", italic!.Text);
  }

  [Fact]
  public void Parse_BoldItalicMarkdown_EmittedAsBoldItalicSpan()
  {
    ParsedDocument doc = Parse("hello ***world*** today");
    TextSpan? boldItalic = doc.Lines[0].Spans.FirstOrDefault(s => s.Type == SpanType.BoldItalic);
    Assert.NotNull(boldItalic);
    Assert.Equal("world", boldItalic!.Text);
  }

  [Fact]
  public void Parse_BoldInsideHyperlinkNeverApplied()
  {
    // The URL text itself contains asterisks that should NOT produce bold spans
    ParsedDocument doc = Parse("https://example.com/**path**");
    TextSpan? link = doc.Lines[0].Spans.FirstOrDefault(s => s.Type == SpanType.Hyperlink);
    Assert.NotNull(link);
    // No bold span should exist
    Assert.DoesNotContain(doc.Lines[0].Spans, s => s.Type == SpanType.Bold);
  }

  [Fact]
  public void Parse_DetectMarkdownInline_Disabled_NoStyledSpans()
  {
    ParserOptions options = new ParserOptions { DetectMarkdownInline = false };
    ParsedDocument doc = TextParser.Parse("**bold** and *italic*", options);
    Assert.All(doc.Lines[0].Spans, s =>
      Assert.True(s.Type == SpanType.PlainText || s.Type == SpanType.Hyperlink));
  }

  // ─── Combined scenarios ───────────────────────────────────────────────────

  [Fact]
  public void Parse_QuoteLineContainingBoldText_BothApplied()
  {
    ParsedDocument doc = Parse("> this is **important**");
    ParsedLine line = doc.Lines[0];
    Assert.Equal(LineType.QuoteDepth1, line.Type);
    TextSpan? bold = line.Spans.FirstOrDefault(s => s.Type == SpanType.Bold);
    Assert.NotNull(bold);
    Assert.Equal("important", bold!.Text);
  }

  [Fact]
  public void Parse_BoldWordFollowedByUrl_BothSpansPresent()
  {
    ParsedDocument doc = Parse("**click** https://example.com");
    ParsedLine line = doc.Lines[0];
    Assert.Contains(line.Spans, s => s.Type == SpanType.Bold && s.Text == "click");
    Assert.Contains(line.Spans, s => s.Type == SpanType.Hyperlink);
  }

  // ─── ParserOptions.Default smoke test ────────────────────────────────────

  [Fact]
  public void ParserOptions_Default_IsSameAsDefaultInstance()
  {
    ParserOptions defaultInstance = new ParserOptions();
    Assert.Equal(defaultInstance, ParserOptions.Default);
    Assert.True(ParserOptions.Default.DetectHyperlinks);
    Assert.True(ParserOptions.Default.DetectMarkdownInline);
    Assert.True(ParserOptions.Default.DetectQuotes);
  }

  // ─── OriginalIndex tracking ───────────────────────────────────────────────

  [Fact]
  public void Parse_OriginalIndex_IsZeroBasedLineIndex()
  {
    ParsedDocument doc = Parse("first\nsecond\nthird");
    Assert.Equal(0, doc.Lines[0].OriginalIndex);
    Assert.Equal(1, doc.Lines[1].OriginalIndex);
    Assert.Equal(2, doc.Lines[2].OriginalIndex);
  }
}
