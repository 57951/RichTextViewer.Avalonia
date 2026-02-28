using Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Documents;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Media;
using RichTextViewer.Avalonia.Model;
using RichTextViewer.Avalonia.Parsing;
using RichTextViewer.Avalonia.Rendering;
using RenderOptions = RichTextViewer.Avalonia.Rendering.RenderOptions;
using Xunit;

// Assembly-level attribute that tells Avalonia.Headless.XUnit which AppBuilder to use
// when initialising the Avalonia platform for [AvaloniaFact] tests in this assembly.
[assembly: AvaloniaTestApplication(typeof(RichTextViewer.Avalonia.Tests.Rendering.HeadlessTestAppBuilder))]

namespace RichTextViewer.Avalonia.Tests.Rendering;

// ─── Headless Avalonia runtime setup ──────────────────────────────────────────

/// <summary>
/// Minimal Avalonia application used solely to satisfy the platform-service
/// requirements of the headless test runtime (e.g. cursor factory, font manager).
/// </summary>
internal sealed class HeadlessTestApp : Application { }

/// <summary>
/// Configures the headless Avalonia platform for unit tests that require
/// Avalonia controls to be instantiated (e.g. <see cref="Button"/>,
/// <see cref="TextBlock"/>).
/// </summary>
internal sealed class HeadlessTestAppBuilder
{
  /// <summary>
  /// Builds a minimal headless Avalonia application.
  /// Called automatically by <c>Avalonia.Headless.XUnit</c> before any
  /// <c>[AvaloniaFact]</c> or <c>[AvaloniaTheory]</c> test runs.
  /// </summary>
  public static AppBuilder BuildAvaloniaApp()
    => AppBuilder
        .Configure<HeadlessTestApp>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true });
}

// ─── Tests ────────────────────────────────────────────────────────────────────

/// <summary>
/// Verifies that hyperlink spans produced by <see cref="DocumentRenderer"/> render as
/// chrome-free inline <see cref="Run"/> elements with the correct visual properties.
/// </summary>
public sealed class DocumentRendererHyperlinkTests
{
  // ─── Helpers ──────────────────────────────────────────────────────────────

  /// <summary>
  /// Returns the single <see cref="SelectableTextBlock"/> produced for the given raw text.
  /// The text must produce exactly one non-blank line.
  /// </summary>
  private static SelectableTextBlock RenderSingleLine(string rawText)
  {
    ParsedDocument document = TextParser.Parse(rawText, ParserOptions.Default);

    RenderOptions options = new RenderOptions
    {
      WordWrap = true,
      FontSize = 14,
      LineHeight = 22,
      ForegroundBrush = Brushes.Black,
      HyperlinkBrush = Brushes.RoyalBlue,
      HighlightBrush = Brushes.Yellow,
      HighlightForegroundBrush = Brushes.Black,
    };

    List<Control> controls = new List<Control>(DocumentRenderer.RenderLines(document, options));

    Assert.Single(controls);

    SelectableTextBlock textBlock = Assert.IsType<SelectableTextBlock>(controls[0]);
    return textBlock;
  }

  // ─── Test 1: Run visual properties ─────────────────────────────────────────

  /// <summary>
  /// Verifies that the <see cref="Run"/> emitted for a hyperlink span carries the
  /// hyperlink foreground brush and an underline decoration, rendering as styled
  /// inline text with no button chrome.
  /// </summary>
  [AvaloniaFact]
  public void HyperlinkRun_HasCorrectForegroundAndUnderlineDecoration()
  {
    SelectableTextBlock textBlock = RenderSingleLine("Visit https://example.com for details");

    Assert.NotNull(textBlock.Inlines);

    // Locate the hyperlink Run - it is the only Run whose TextDecorations is set.
    Run? hyperlinkRun = null;
    foreach (Inline inline in textBlock.Inlines)
    {
      if (inline is Run candidate && candidate.TextDecorations is not null)
      {
        hyperlinkRun = candidate;
        break;
      }
    }

    Assert.NotNull(hyperlinkRun);

    // ── Foreground: the hyperlink brush must be applied ──

    Assert.NotNull(hyperlinkRun.Foreground);
    Assert.Equal(Brushes.RoyalBlue, hyperlinkRun.Foreground);

    // ── TextDecorations: underline must be applied ──

    Assert.Same(TextDecorations.Underline, hyperlinkRun.TextDecorations);

    // ── No InlineUIContainer or Button - the inline is a plain Run ──

    Assert.IsType<Run>(hyperlinkRun);
  }

  // ─── Test 2: Inline position within the TextBlock ─────────────────────────

  /// <summary>
  /// Verifies that the hyperlink <see cref="Run"/> sits at index 1 in the
  /// the <see cref="SelectableTextBlock"/> Inlines collection, preceded by a <see cref="Run"/>
  /// containing the pre-link text and followed by a <see cref="Run"/> containing
  /// the post-link text.
  /// </summary>
  [AvaloniaFact]
  public void HyperlinkRun_SitsAtCorrectInlinePosition()
  {
    SelectableTextBlock textBlock = RenderSingleLine("Visit https://example.com for details");

    Assert.NotNull(textBlock.Inlines);

    InlineCollection inlines = textBlock.Inlines;

    // "Visit " + hyperlink Run + " for details" = three Runs
    Assert.Equal(3, inlines.Count);

    // Index 0: Run containing the pre-link plain text
    Run preRun = Assert.IsType<Run>(inlines[0]);
    Assert.Equal("Visit ", preRun.Text);

    // Index 1: Run containing the hyperlink text, styled with underline and foreground
    Run hyperlinkRun = Assert.IsType<Run>(inlines[1]);
    Assert.NotNull(hyperlinkRun.Foreground);
    Assert.Same(TextDecorations.Underline, hyperlinkRun.TextDecorations);

    // Index 2: Run containing the post-link plain text
    Run postRun = Assert.IsType<Run>(inlines[2]);
    Assert.Equal(" for details", postRun.Text);
  }

  // ─── Test 3: Visited hyperlink uses VisitedHyperlinkBrush ─────────────────

  /// <summary>
  /// Verifies that a hyperlink URL is rendered using <see cref="RenderOptions.VisitedHyperlinkBrush"/>
  /// when both <see cref="RenderOptions.IsUrlVisited"/> and <see cref="RenderOptions.VisitedHyperlinkBrush"/>
  /// are set and the delegate returns <see langword="true"/>.
  /// </summary>
  [AvaloniaFact]
  public void VisitedHyperlinkRun_UsesVisitedBrush_WhenBothPropertiesSet()
  {
    ParsedDocument document = TextParser.Parse("Visit https://example.com for details", ParserOptions.Default);

    RenderOptions options = new RenderOptions
    {
      WordWrap = true,
      FontSize = 14,
      LineHeight = 22,
      ForegroundBrush = Brushes.Black,
      HyperlinkBrush = Brushes.RoyalBlue,
      VisitedHyperlinkBrush = Brushes.Purple,
      IsUrlVisited = _ => true,
      HighlightBrush = Brushes.Yellow,
      HighlightForegroundBrush = Brushes.Black,
    };

    List<Control> controls = new List<Control>(DocumentRenderer.RenderLines(document, options));
    SelectableTextBlock textBlock = Assert.IsType<SelectableTextBlock>(controls[0]);

    Assert.NotNull(textBlock.Inlines);

    Run hyperlinkRun = Assert.IsType<Run>(textBlock.Inlines[1]);
    Assert.Equal(Brushes.Purple, hyperlinkRun.Foreground);
  }

  // ─── Test 4: No visited brush when IsUrlVisited is null ───────────────────

  /// <summary>
  /// Verifies that when <see cref="RenderOptions.IsUrlVisited"/> is <see langword="null"/>,
  /// the hyperlink renders using <see cref="RenderOptions.HyperlinkBrush"/> even when
  /// <see cref="RenderOptions.VisitedHyperlinkBrush"/> is set.
  /// </summary>
  [AvaloniaFact]
  public void VisitedHyperlinkRun_UsesDefaultBrush_WhenIsUrlVisitedIsNull()
  {
    ParsedDocument document = TextParser.Parse("Visit https://example.com for details", ParserOptions.Default);

    RenderOptions options = new RenderOptions
    {
      WordWrap = true,
      FontSize = 14,
      LineHeight = 22,
      ForegroundBrush = Brushes.Black,
      HyperlinkBrush = Brushes.RoyalBlue,
      VisitedHyperlinkBrush = Brushes.Purple,
      IsUrlVisited = null,
      HighlightBrush = Brushes.Yellow,
      HighlightForegroundBrush = Brushes.Black,
    };

    List<Control> controls = new List<Control>(DocumentRenderer.RenderLines(document, options));
    SelectableTextBlock textBlock = Assert.IsType<SelectableTextBlock>(controls[0]);

    Assert.NotNull(textBlock.Inlines);

    Run hyperlinkRun = Assert.IsType<Run>(textBlock.Inlines[1]);
    Assert.Equal(Brushes.RoyalBlue, hyperlinkRun.Foreground);
  }

  // ─── Test 5: No visited brush when VisitedHyperlinkBrush is null ──────────

  /// <summary>
  /// Verifies that when <see cref="RenderOptions.VisitedHyperlinkBrush"/> is
  /// <see langword="null"/>, the hyperlink renders using <see cref="RenderOptions.HyperlinkBrush"/>
  /// even when <see cref="RenderOptions.IsUrlVisited"/> returns <see langword="true"/>.
  /// </summary>
  [AvaloniaFact]
  public void VisitedHyperlinkRun_UsesDefaultBrush_WhenVisitedBrushIsNull()
  {
    ParsedDocument document = TextParser.Parse("Visit https://example.com for details", ParserOptions.Default);

    RenderOptions options = new RenderOptions
    {
      WordWrap = true,
      FontSize = 14,
      LineHeight = 22,
      ForegroundBrush = Brushes.Black,
      HyperlinkBrush = Brushes.RoyalBlue,
      VisitedHyperlinkBrush = null,
      IsUrlVisited = _ => true,
      HighlightBrush = Brushes.Yellow,
      HighlightForegroundBrush = Brushes.Black,
    };

    List<Control> controls = new List<Control>(DocumentRenderer.RenderLines(document, options));
    SelectableTextBlock textBlock = Assert.IsType<SelectableTextBlock>(controls[0]);

    Assert.NotNull(textBlock.Inlines);

    Run hyperlinkRun = Assert.IsType<Run>(textBlock.Inlines[1]);
    Assert.Equal(Brushes.RoyalBlue, hyperlinkRun.Foreground);
  }

  // ─── Test 6: UnderlineHyperlinks = false omits text decorations ───────────

  /// <summary>
  /// Verifies that when <see cref="RenderOptions.UnderlineHyperlinks"/> is
  /// <see langword="false"/>, the hyperlink <see cref="Run"/> has no text decorations,
  /// while retaining its foreground brush colour and click behaviour.
  /// </summary>
  [AvaloniaFact]
  public void UnderlineHyperlinks_False_ProducesNullTextDecorations()
  {
    ParsedDocument document = TextParser.Parse("Visit https://example.com for details", ParserOptions.Default);

    RenderOptions options = new RenderOptions
    {
      WordWrap = true,
      FontSize = 14,
      LineHeight = 22,
      ForegroundBrush = Brushes.Black,
      HyperlinkBrush = Brushes.RoyalBlue,
      UnderlineHyperlinks = false,
      HighlightBrush = Brushes.Yellow,
      HighlightForegroundBrush = Brushes.Black,
    };

    List<Control> controls = new List<Control>(DocumentRenderer.RenderLines(document, options));
    SelectableTextBlock textBlock = Assert.IsType<SelectableTextBlock>(controls[0]);

    Assert.NotNull(textBlock.Inlines);

    Run hyperlinkRun = Assert.IsType<Run>(textBlock.Inlines[1]);
    Assert.Equal(Brushes.RoyalBlue, hyperlinkRun.Foreground);
    Assert.Null(hyperlinkRun.TextDecorations);
  }
}
