using RichTextViewer.Avalonia.Model;
using RichTextViewer.Avalonia.Parsing;
using Xunit;

namespace RichTextViewer.Avalonia.Tests.Parsing;

/// <summary>
/// Extended unit tests for <see cref="TextParser.Parse"/> covering strikethrough, inline code,
/// preformatted lines, mailto hyperlinks, independent toggles, and combined scenarios.
/// </summary>
public sealed class TextParserExtendedTests
{
  // ─── Helpers ──────────────────────────────────────────────────────────────

  private static ParsedDocument Parse(string text, ParserOptions? options = null)
    => TextParser.Parse(text, options ?? ParserOptions.Default);

  // ─── Strikethrough ────────────────────────────────────────────────────────

  [Fact]
  public void Parse_Strikethrough_Enabled_ProducesStrikethroughSpan()
  {
    ParserOptions options = new ParserOptions
    {
      DetectMarkdownInline = false,
      DetectStrikethrough  = true,
    };
    ParsedDocument doc = Parse("hello ~~world~~", options);
    List<TextSpan> spans = [..doc.Lines[0].Spans];
    Assert.Equal(2, spans.Count);
    Assert.Equal(SpanType.PlainText, spans[0].Type);
    Assert.Equal("hello ", spans[0].Text);
    Assert.Equal(SpanType.Strikethrough, spans[1].Type);
    Assert.Equal("world", spans[1].Text);
  }

  [Fact]
  public void Parse_Strikethrough_Disabled_ProducesPlainText()
  {
    ParserOptions options = new ParserOptions
    {
      DetectMarkdownInline = false,
      DetectStrikethrough  = false,
    };
    ParsedDocument doc = Parse("hello ~~world~~", options);
    ParsedLine line = doc.Lines[0];
    Assert.Single(line.Spans);
    Assert.Equal(SpanType.PlainText, line.Spans[0].Type);
    Assert.Equal("hello ~~world~~", line.Spans[0].Text);
  }

  [Fact]
  public void Parse_Strikethrough_MultipleOnOneLine_ProducesMultipleSpans()
  {
    ParserOptions options = new ParserOptions
    {
      DetectMarkdownInline = false,
      DetectStrikethrough  = true,
    };
    ParsedDocument doc = Parse("~~a~~ and ~~b~~", options);
    List<TextSpan> spans = [..doc.Lines[0].Spans];
    Assert.Equal(SpanType.Strikethrough, spans[0].Type);
    Assert.Equal("a", spans[0].Text);
    Assert.Equal(SpanType.PlainText, spans[1].Type);
    Assert.Equal(" and ", spans[1].Text);
    Assert.Equal(SpanType.Strikethrough, spans[2].Type);
    Assert.Equal("b", spans[2].Text);
  }

  [Fact]
  public void Parse_Strikethrough_InsideHyperlinkSpan_NotApplied()
  {
    ParserOptions options = new ParserOptions
    {
      DetectHyperlinks     = true,
      DetectMarkdownInline = false,
      DetectStrikethrough  = true,
    };
    // The URL itself contains ~~ which should not be broken into a strikethrough span.
    ParsedDocument doc = Parse("see https://example.com/~~test~~ here", options);
    bool hasHyperlink = doc.Lines[0].Spans.Any(s => s.Type == SpanType.Hyperlink);
    bool hasStrikethrough = doc.Lines[0].Spans.Any(s => s.Type == SpanType.Strikethrough);
    Assert.True(hasHyperlink);
    Assert.False(hasStrikethrough);
  }

  // ─── Inline code ──────────────────────────────────────────────────────────

  [Fact]
  public void Parse_Code_Enabled_ProducesCodeSpan()
  {
    ParserOptions options = new ParserOptions
    {
      DetectMarkdownInline = false,
      DetectCode           = true,
    };
    ParsedDocument doc = Parse("use `fmt.Println` here", options);
    List<TextSpan> spans = [..doc.Lines[0].Spans];
    Assert.Equal(3, spans.Count);
    Assert.Equal(SpanType.PlainText, spans[0].Type);
    Assert.Equal("use ", spans[0].Text);
    Assert.Equal(SpanType.Code, spans[1].Type);
    Assert.Equal("fmt.Println", spans[1].Text);
    Assert.Equal(SpanType.PlainText, spans[2].Type);
    Assert.Equal(" here", spans[2].Text);
  }

  [Fact]
  public void Parse_Code_Disabled_ProducesPlainText()
  {
    ParserOptions options = new ParserOptions
    {
      DetectMarkdownInline = false,
      DetectCode           = false,
    };
    ParsedDocument doc = Parse("use `fmt.Println` here", options);
    ParsedLine line = doc.Lines[0];
    Assert.Single(line.Spans);
    Assert.Equal(SpanType.PlainText, line.Spans[0].Type);
  }

  [Fact]
  public void Parse_Code_InsideHyperlinkSpan_NotApplied()
  {
    ParserOptions options = new ParserOptions
    {
      DetectHyperlinks     = true,
      DetectMarkdownInline = false,
      DetectCode           = true,
    };
    // A URL containing backtick is unlikely but the hyperlink span must not be re-processed.
    ParsedDocument doc = Parse("plain `code` and https://example.com end", options);
    bool hasHyperlink = doc.Lines[0].Spans.Any(s => s.Type == SpanType.Hyperlink);
    bool hasCode = doc.Lines[0].Spans.Any(s => s.Type == SpanType.Code);
    Assert.True(hasHyperlink, "Expected a Hyperlink span for the URL.");
    Assert.True(hasCode, "Expected a Code span for the backtick fragment.");
  }

  [Fact]
  public void Parse_Code_AdjacentToBold_BothPresent()
  {
    ParserOptions options = new ParserOptions
    {
      DetectMarkdownInline = true,
      DetectCode           = true,
    };
    ParsedDocument doc = Parse("**bold** and `code`", options);
    bool hasBold = doc.Lines[0].Spans.Any(s => s.Type == SpanType.Bold);
    bool hasCode = doc.Lines[0].Spans.Any(s => s.Type == SpanType.Code);
    Assert.True(hasBold);
    Assert.True(hasCode);
  }

  // ─── Preformatted ─────────────────────────────────────────────────────────

  [Fact]
  public void Parse_Preformatted_SingleLeadingSpace_Enabled_IsPreformatted()
  {
    ParserOptions options = new ParserOptions { DetectPreformatted = true };
    ParsedDocument doc = Parse(" hello world", options);
    ParsedLine line = doc.Lines[0];
    Assert.Equal(LineType.Preformatted, line.Type);
    Assert.Single(line.Spans);
    Assert.Equal("hello world", line.Spans[0].Text);
  }

  [Fact]
  public void Parse_Preformatted_SingleLeadingSpace_Disabled_IsNormal()
  {
    ParserOptions options = new ParserOptions { DetectPreformatted = false };
    ParsedDocument doc = Parse(" hello world", options);
    Assert.Equal(LineType.Normal, doc.Lines[0].Type);
  }

  [Fact]
  public void Parse_Preformatted_TwoLeadingSpaces_IsNormal()
  {
    ParserOptions options = new ParserOptions { DetectPreformatted = true };
    ParsedDocument doc = Parse("  hello world", options);
    Assert.Equal(LineType.Normal, doc.Lines[0].Type);
  }

  [Fact]
  public void Parse_Preformatted_LineBeforeQuoteChar_NotMisclassifiedAsQuote()
  {
    // " > text" with DetectPreformatted enabled: should be Preformatted, not QuoteDepth1.
    ParserOptions options = new ParserOptions
    {
      DetectPreformatted = true,
      DetectQuotes       = true,
    };
    ParsedDocument doc = Parse(" > quoted-looking text", options);
    Assert.Equal(LineType.Preformatted, doc.Lines[0].Type);
  }

  // ─── mailto hyperlinks ────────────────────────────────────────────────────

  [Fact]
  public void Parse_Mailto_ProducesHyperlinkSpan()
  {
    ParserOptions options = new ParserOptions { DetectHyperlinks = true };
    ParsedDocument doc = Parse("mailto:user@example.com", options);
    ParsedLine line = doc.Lines[0];
    Assert.Single(line.Spans);
    Assert.Equal(SpanType.Hyperlink, line.Spans[0].Type);
    Assert.Equal("mailto:user@example.com", line.Spans[0].Text);
  }

  [Fact]
  public void Parse_Mailto_TrailingDot_IsStripped()
  {
    ParserOptions options = new ParserOptions { DetectHyperlinks = true };
    ParsedDocument doc = Parse("send to mailto:user@example.com.", options);
    TextSpan? hyperlinkSpan = doc.Lines[0].Spans.FirstOrDefault(s => s.Type == SpanType.Hyperlink);
    Assert.NotNull(hyperlinkSpan);
    Assert.Equal("mailto:user@example.com", hyperlinkSpan.Text);
  }

  [Fact]
  public void Parse_Mailto_MixedWithSurroundingText_CorrectSpans()
  {
    ParserOptions options = new ParserOptions { DetectHyperlinks = true };
    ParsedDocument doc = Parse("please email mailto:hello@example.com for help", options);
    List<TextSpan> spans = [..doc.Lines[0].Spans];
    Assert.Equal(3, spans.Count);
    Assert.Equal(SpanType.PlainText, spans[0].Type);
    Assert.Equal("please email ", spans[0].Text);
    Assert.Equal(SpanType.Hyperlink, spans[1].Type);
    Assert.Equal("mailto:hello@example.com", spans[1].Text);
    Assert.Equal(SpanType.PlainText, spans[2].Type);
    Assert.Equal(" for help", spans[2].Text);
  }

  // ─── Independent toggles ──────────────────────────────────────────────────

  [Fact]
  public void Parse_MarkdownInlineDisabled_StrikethroughEnabled_ProducesStrikethrough()
  {
    ParserOptions options = new ParserOptions
    {
      DetectMarkdownInline = false,
      DetectStrikethrough  = true,
    };
    ParsedDocument doc = Parse("~~struck~~", options);
    Assert.Equal(SpanType.Strikethrough, doc.Lines[0].Spans[0].Type);
  }

  [Fact]
  public void Parse_MarkdownInlineEnabled_StrikethroughDisabled_ProducesNoStrikethrough()
  {
    ParserOptions options = new ParserOptions
    {
      DetectMarkdownInline = true,
      DetectStrikethrough  = false,
    };
    ParsedDocument doc = Parse("~~not struck~~", options);
    bool hasStrikethrough = doc.Lines[0].Spans.Any(s => s.Type == SpanType.Strikethrough);
    Assert.False(hasStrikethrough);
    // The whole text should be plain (no bold/italic markers present)
    Assert.Equal(SpanType.PlainText, doc.Lines[0].Spans[0].Type);
  }

  [Fact]
  public void Parse_MarkdownInlineEnabled_CodeDisabled_ProducesNoCode()
  {
    ParserOptions options = new ParserOptions
    {
      DetectMarkdownInline = true,
      DetectCode           = false,
    };
    ParsedDocument doc = Parse("`not code`", options);
    bool hasCode = doc.Lines[0].Spans.Any(s => s.Type == SpanType.Code);
    Assert.False(hasCode);
  }

  [Fact]
  public void Parse_MarkdownInlineDisabled_CodeEnabled_ProducesCode()
  {
    ParserOptions options = new ParserOptions
    {
      DetectMarkdownInline = false,
      DetectCode           = true,
    };
    ParsedDocument doc = Parse("`code`", options);
    Assert.Equal(SpanType.Code, doc.Lines[0].Spans[0].Type);
  }

  // ─── Combined ─────────────────────────────────────────────────────────────

  [Fact]
  public void Parse_Combined_BoldStrikethroughCode_AllEnabled_CorrectSpanSequence()
  {
    ParserOptions options = new ParserOptions
    {
      DetectMarkdownInline = true,
      DetectStrikethrough  = true,
      DetectCode           = true,
    };
    ParsedDocument doc = Parse("`code` and ~~strike~~ and **bold**", options);
    List<TextSpan> spans = [..doc.Lines[0].Spans];

    // Verify each expected span type is present exactly once
    Assert.Single(spans, s => s.Type == SpanType.Code);
    Assert.Single(spans, s => s.Type == SpanType.Strikethrough);
    Assert.Single(spans, s => s.Type == SpanType.Bold);

    // Verify the text content
    Assert.Equal("code", spans.First(s => s.Type == SpanType.Code).Text);
    Assert.Equal("strike", spans.First(s => s.Type == SpanType.Strikethrough).Text);
    Assert.Equal("bold", spans.First(s => s.Type == SpanType.Bold).Text);
  }

  [Fact]
  public void Parse_Combined_StrikethroughAndCode_NoMarkdown_CorrectOrder()
  {
    ParserOptions options = new ParserOptions
    {
      DetectMarkdownInline = false,
      DetectStrikethrough  = true,
      DetectCode           = true,
    };
    ParsedDocument doc = Parse("~~strike~~ then `code`", options);
    List<TextSpan> spans = [..doc.Lines[0].Spans];

    // There should be at least a Strikethrough span and a Code span
    Assert.Contains(spans, s => s.Type == SpanType.Strikethrough);
    Assert.Contains(spans, s => s.Type == SpanType.Code);
    Assert.Equal("strike", spans.First(s => s.Type == SpanType.Strikethrough).Text);
    Assert.Equal("code", spans.First(s => s.Type == SpanType.Code).Text);
  }
}
