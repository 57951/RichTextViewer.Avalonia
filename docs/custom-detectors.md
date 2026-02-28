# Custom Detectors

## What a Custom Detector Is

A custom detector is a class that implements `ISpanDetector`. It plugs into the parsing pipeline to detect domain-specific syntax that the built-in parser does not handle — for example, ticket references, mention syntax, or proprietary link formats. Custom detectors are applied in registration order after all built-in detection passes have completed. Each detector receives only `SpanType.PlainText` spans; already-detected spans (hyperlinks, bold, italic, etc.) are passed through unchanged.

---

## The Interface

```csharp
namespace RichTextViewer.Avalonia;


using RichTextViewer.Avalonia.Model;


/// <summary>
/// Defines the interface for custom span detectors that can be added to the parsing process via <see cref="ParserOptions.CustomDetectors"/>.
/// </summary>
/// <remarks>
/// Custom detectors are invoked for all plain-text spans after all built-in detection
/// passes. They are applied in the order they are registered in
/// <see cref="ParserOptions.CustomDetectors"/>; if multiple detectors target the same
/// text, they are applied sequentially in registration order.
/// </remarks>
public interface ISpanDetector
{
  /// <summary>
  /// Attempts to find custom spans in a plain-text string.
  /// Called only on PlainText spans after all built-in detection passes.
  /// </summary>
  /// <remarks>
  /// The returned spans may be of any <see cref="SpanType"/>. Returning a span with
  /// <see cref="SpanType.Hyperlink"/> is supported; the library will render it as a
  /// clickable hyperlink using <see cref="TextSpan.Url"/> (falling back to
  /// <see cref="TextSpan.Text"/> if <see cref="TextSpan.Url"/> is null). All hyperlink
  /// clicks remain subject to the library's scheme allowlist regardless of origin.
  /// <para>
  /// When returning a <see cref="SpanType.Hyperlink"/> span, ensure that
  /// <see cref="TextSpan.Text"/> (the visible label) and <see cref="TextSpan.Url"/>
  /// (the navigation target) are consistent with each other. A detector that sets
  /// <c>Text</c> to one domain and <c>Url</c> to a different destination creates a
  /// UI-level misdirection hazard: the user sees one address but navigates to another.
  /// The library's scheme allowlist and blocklist protect against dangerous scheme
  /// classes but cannot protect against misdirection within the permitted scheme set.
  /// </para>
  /// </remarks>
  /// <param name="text">The plain-text string to analyze.</param>
  /// <returns>A list of detected <see cref="TextSpan"/> instances.</returns>
  IReadOnlyList<TextSpan> Detect(string text);
}
```

---

## Contract Rules

A correct `ISpanDetector` implementation must follow these rules:

1. **Full coverage without gaps or overlaps** — the returned spans must cover the complete input `text` string without leaving any characters unaccounted for and without two spans claiming the same character position. Every character of `text` must appear in exactly one returned span.

2. **`TextSpan.Text` must never be null** — `TextSpan` takes a `string` (non-nullable) for `Text`. A null display text is a contract violation and will cause a `NullReferenceException` downstream.

3. **Only `PlainText` spans are passed to custom detectors** — the built-in pipeline runs first. By the time your detector is called, hyperlinks, bold, italic, bold-italic, strikethrough, and code spans have already been extracted from the line. Your detector receives only the plain-text fragments that remain.

4. **`SpanType.Hyperlink` spans are valid return values** — returning a span with `Type = SpanType.Hyperlink` is supported. The library renders it as a clickable hyperlink using `TextSpan.Url` as the navigation target, falling back to `TextSpan.Text` if `Url` is `null`. All hyperlink clicks remain subject to the library's scheme allowlist and blocklist regardless of origin.

5. **Misdirection is a security concern** — returning a `SpanType.Hyperlink` span where `TextSpan.Text` (the visible label) and `TextSpan.Url` (the navigation target) point to different destinations creates a UI-level phishing surface. The user sees one address but navigates to another. The library's scheme controls protect against dangerous scheme classes but cannot detect this form of misdirection. Implementors are responsible for keeping `Text` and `Url` consistent.

6. **Detectors are chained in registration order** — the output of detector N becomes the input to detector N+1. If detector 1 converts a `PlainText` span into a `Hyperlink` span, detector 2 will not see that span because it is no longer `PlainText`.

---

## Registration

### In XAML

```xml
<rtv:RichTextViewer x:Name="Viewer">
  <rtv:RichTextViewer.CustomDetectors>
    <local:TicketReferenceDetector />
  </rtv:RichTextViewer.CustomDetectors>
</rtv:RichTextViewer>
```

### In C#

```csharp
using RichTextViewer.Avalonia.Controls;

Viewer.CustomDetectors = [new TicketReferenceDetector()];
```

To register multiple detectors in order:

```csharp
Viewer.CustomDetectors = [new TicketReferenceDetector(), new MentionDetector()];
```

---

## Worked Example: Ticket Reference Detector

The following detector finds `ISSUE-1234` style ticket references and renders them as hyperlinks pointing to a placeholder issue tracker URL.

```csharp
using System.Text.RegularExpressions;
using RichTextViewer.Avalonia;
using RichTextViewer.Avalonia.Model;

namespace MyApp;

/// <summary>
/// Detects ISSUE-1234 style ticket references and renders them as hyperlinks.
/// </summary>
public sealed class TicketReferenceDetector : ISpanDetector
{
  private static readonly Regex TicketPattern =
    new Regex(@"ISSUE-\d+", RegexOptions.Compiled);

  public IReadOnlyList<TextSpan> Detect(string text)
  {
    List<TextSpan> spans = new();
    int position = 0;

    foreach (Match match in TicketPattern.Matches(text))
    {
      // Plain text before the match.
      if (match.Index > position)
      {
        spans.Add(new TextSpan(
          text[position..match.Index],
          SpanType.PlainText));
      }

      // The ticket reference as a hyperlink.
      string ticketId = match.Value;
      string url = $"https://issues.example.com/browse/{ticketId}";
      spans.Add(new TextSpan(ticketId, SpanType.Hyperlink, Url: url));

      position = match.Index + match.Length;
    }

    // Remaining plain text after the last match.
    if (position < text.Length)
    {
      spans.Add(new TextSpan(text[position..], SpanType.PlainText));
    }

    // If no matches were found, return the original text as a single plain span.
    if (spans.Count == 0)
    {
      spans.Add(new TextSpan(text, SpanType.PlainText));
    }

    return spans;
  }
}
```

Register the detector on the control:

```csharp
using RichTextViewer.Avalonia.Controls;

Viewer.CustomDetectors = [new TicketReferenceDetector()];
```

With this detector registered, the text `"See ISSUE-4201 for the reproduction steps"` renders with `ISSUE-4201` as a clickable hyperlink pointing to `https://issues.example.com/browse/ISSUE-4201`, subject to `AllowedUrlSchemes` containing `"https"` (the default).

---

## License

`RichTextViewer.Avalonia` is released under the [GNU Affero General Public License v3.0](LICENSE).
