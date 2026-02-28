# Configuration

All properties on `RichTextViewer.Avalonia` can be set in XAML, in code-behind, or via data binding. Any change to a rendering property triggers a full re-parse and re-render automatically. Changes to `FindTerm` are debounced by 150ms before triggering a re-render; all other property changes render immediately.

## Content Properties

### `Text`

| | |
|---|---|
| **Type** | `string` |
| **Default** | `""` (empty string) |

The raw text content to display. The control parses and renders it synchronously on the Avalonia UI thread whenever this property changes.

```xml
<rtv:RichTextViewer Text="{Binding MessageBody}" />
```

> Very large values (beyond approximately 500KB or 10,000 lines) may cause a perceptible UI freeze on modest hardware. See [known-limitations.md](known-limitations.md) for details.

### `FindTerm`

| | |
|---|---|
| **Type** | `string?` |
| **Default** | `null` |

The current search term. All case-insensitive matches in the rendered output are highlighted. Set to `null` or an empty string to clear highlighting. Changes are debounced by 150ms before re-rendering. See [find.md](find.md) for full details.

```xml
<rtv:RichTextViewer FindTerm="{Binding SearchText}" />
```

---

## Parser Feature Flags

### `EnableHyperlinks`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `true` |

When `true`, HTTP, HTTPS, FTP, and `mailto:` links in the text are detected and rendered as clickable hyperlinks. Disable to treat all text as plain content.

```xml
<rtv:RichTextViewer EnableHyperlinks="False" />
```

### `EnableMarkdownInline`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `true` |

When `true`, inline Markdown emphasis syntax is detected: `***bold-italic***`, `**bold**`, `*italic*`, and `_italic_`. Each is rendered with the corresponding font styling.

```xml
<rtv:RichTextViewer EnableMarkdownInline="False" />
```

### `DetectStrikethrough`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `false` |

When `true`, `~~text~~` is detected and rendered with strikethrough decoration. Disabled by default to avoid false positives in text that uses tildes for other purposes.

```xml
<rtv:RichTextViewer DetectStrikethrough="True" />
```

### `DetectCode`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `false` |

When `true`, `` `code` `` spans are detected and rendered in the `MonospaceFontFamily` with an optional `CodeBackgroundBrush` tint.

```xml
<rtv:RichTextViewer DetectCode="True" />
```

### `DetectPreformatted`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `false` |

When `true`, lines beginning with a single leading space are classified as `LineType.Preformatted` and rendered in the `MonospaceFontFamily` without any inline Markdown processing. This follows the Gopher convention for preformatted text.

```xml
<rtv:RichTextViewer DetectPreformatted="True" />
```

### `EnableQuoteStyling`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `true` |

When `true`, lines beginning with leading `>` characters are classified by quote depth (1–3+) and rendered with a coloured left-border bar and indentation. Disable to treat `>` as plain text.

```xml
<rtv:RichTextViewer EnableQuoteStyling="False" />
```

> When both `EnableQuoteStyling` and `DetectPreformatted` are enabled simultaneously, a line beginning with a single space followed immediately by `>` is classified as preformatted rather than quoted. See [known-limitations.md](known-limitations.md).

## Extended Quote Detection Flags

### `DetectInitialsQuoting`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `false` |

When `true`, initials-style quote markers are detected: one or two alphanumeric characters immediately followed by one or more `>` characters with no space between them (e.g. `AG>`, `pF>`, `Ni>>`). The number of `>` characters after the initials contributes to the quote depth. When combined with `EnableQuoteStyling`, both initials tokens and bare `>` tokens are counted toward quote depth on the same line.

```xml
<rtv:RichTextViewer DetectInitialsQuoting="True" />
```

### `DetectDashQuoting`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `false` |

When `true`, dash-prefix quote markers are detected: a `-` character (optionally preceded by whitespace) immediately followed by one or more `>` characters (e.g. `->`, `->>`). The dash itself does not contribute to quote depth; only the trailing `>` characters are counted.

```xml
<rtv:RichTextViewer DetectDashQuoting="True" />
```

### `KeepInitialsInQuoteText`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `false` |

When `true` (and `DetectInitialsQuoting` is also `true`), the author initials and `InitialsDelimiter` are prepended to the rendered quote content. When `false`, the initials are stripped and only the quoted text is rendered.

```xml
<rtv:RichTextViewer KeepInitialsInQuoteText="True" />
```

### `InitialsDelimiter`

| | |
|---|---|
| **Type** | `string` |
| **Default** | `">"` |

The delimiter shown after author initials in the rendered text when `KeepInitialsInQuoteText` is `true`. For example, with the default delimiter, `AG> some text` renders as `AG> some text` in the quote colour. Set to an empty string to show only the initials with no separator.

```xml
<rtv:RichTextViewer InitialsDelimiter="&gt;" />
```

### `EmptyQuoteLineIsBlank`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `false` |

When `true`, a quoted line whose content is entirely empty or whitespace after stripping the quote markers is rendered as a blank spacer rather than as an empty quoted line with a visible left-border bar.

```xml
<rtv:RichTextViewer EmptyQuoteLineIsBlank="True" />
```

### `DetectDecorativeDividers`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `true` |

When `true`, lines beginning with `>` whose content after stripping quote markers consists entirely of non-alphanumeric, non-whitespace characters are classified as normal text rather than quoted lines. This prevents decorative dividers such as `>===<` and `>----<` from being misclassified as depth-one quoted lines.

```xml
<rtv:RichTextViewer DetectDecorativeDividers="False" />
```

---

## Hyperlink and Scheme Configuration

### `AllowedUrlSchemes`

| | |
|---|---|
| **Type** | `IReadOnlyList<string>` |
| **Default** | `["http", "https", "ftp", "mailto"]` |

The URL schemes that are both detected as hyperlinks in text and permitted to be launched when clicked. Each entry is the bare scheme name without a trailing colon or slashes (e.g. `"telnet"`, not `"telnet://"`). Scheme names are matched case-insensitively.

`mailto` must be present in this list for `mailto:` links to be openable when clicked. The parser detects `mailto:` links unconditionally, but the click handler checks this list before launching. If `mailto` is absent, links are styled and displayed but clicking them does nothing.

To support additional protocols, extend the list:

```csharp
Viewer.AllowedUrlSchemes = ["http", "https", "ftp", "mailto", "telnet", "ssh", "gopher"];
```

The allowlist is enforced at **both** parse time (detection) and click time (launch). A scheme detected during parsing but absent at click time is styled visually as a hyperlink but silently does nothing when clicked.

> **Warning** — The following schemes are unconditionally blocked by the library regardless of what you add to `AllowedUrlSchemes`: `javascript`, `data`, `vbscript`, `file`, `blob`, `ws`, and `wss`. Adding any of these has no effect on detection and they will never be launched. See [security.md](security.md) for a full explanation.

---

## Display Properties

### `WordWrap`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `true` |

When `true`, lines wrap at the container boundary. When `false`, the content scrolls horizontally.

```xml
<rtv:RichTextViewer WordWrap="False" />
```

### `MessageFontFamily`

| | |
|---|---|
| **Type** | `FontFamily` |
| **Default** | `FontFamily.Default` |

The font family applied to every rendered line. Override with any installed font family.

```xml
<rtv:RichTextViewer MessageFontFamily="Segoe UI, sans-serif" />
```

### `MessageFontSize`

| | |
|---|---|
| **Type** | `double` |
| **Default** | `14.0` |

The font size in device-independent pixels applied to every rendered line.

```xml
<rtv:RichTextViewer MessageFontSize="16" />
```

### `MessageLineHeight`

| | |
|---|---|
| **Type** | `double` |
| **Default** | `22.0` |

The fixed height in device-independent pixels used for blank-line spacer elements.

```xml
<rtv:RichTextViewer MessageLineHeight="24" />
```

### `MessageForeground`

| | |
|---|---|
| **Type** | `IBrush` |
| **Default** | `Brushes.Black` |

The foreground brush applied to normal (non-quoted) lines.

```xml
<rtv:RichTextViewer MessageForeground="#FF333333" />
```

### `MonospaceFontFamily`

| | |
|---|---|
| **Type** | `FontFamily` |
| **Default** | `FontFamily.Default` |

The font family used for `SpanType.Code` inline spans and `LineType.Preformatted` lines. Set this to a monospace font appropriate for your target platform; the default (`FontFamily.Default`) is a proportional font and will not render code spans as expected.

```xml
<rtv:RichTextViewer MonospaceFontFamily="Courier New, Courier, monospace" />
```

### `CodeBackgroundBrush`

| | |
|---|---|
| **Type** | `IBrush?` |
| **Default** | `null` |

The background brush applied to inline `SpanType.Code` spans. When `null`, no background tint is applied.

```xml
<rtv:RichTextViewer CodeBackgroundBrush="#FFE8E8E8" />
```

### `HyperlinkBrush`

| | |
|---|---|
| **Type** | `IBrush` |
| **Default** | `Brushes.RoyalBlue` |

The foreground brush applied to hyperlink spans.

```xml
<rtv:RichTextViewer HyperlinkBrush="#FF0066CC" />
```

### `VisitedHyperlinkBrush` and `IsUrlVisited`

| Property | Type | Default |
|---|---|---|
| `VisitedHyperlinkBrush` | `IBrush?` | `null` |
| `IsUrlVisited` | `Func<string, bool>?` | `null` |

These two properties work as a pair to enable visited-link colouring. Both must be non-`null` for visited colouring to take effect. `IsUrlVisited` is a delegate invoked at render time with the URL of each hyperlink; when it returns `true`, the link is coloured with `VisitedHyperlinkBrush` instead of `HyperlinkBrush`. Visited-URL tracking is entirely the consuming application's responsibility — **the library never stores, reads, or writes visited state.**

```csharp
Viewer.VisitedHyperlinkBrush = Brushes.Purple;
Viewer.IsUrlVisited = url => _visitedUrls.Contains(url);
```

### `UnderlineHyperlinks`

| | |
|---|---|
| **Type** | `bool` |
| **Default** | `true` |

When `false`, hyperlinks retain their brush colour and click behaviour but are rendered without an underline decoration.

```xml
<rtv:RichTextViewer UnderlineHyperlinks="False" />
```

## Quote Indent Properties

The quote indent properties control the left margin applied to lines at each quote depth level. The `RichTextViewer` control's styled-property defaults differ from the `RenderOptions` defaults used by the lower-level `DocumentRenderer` API.

| Property | Control default | `RenderOptions` default |
|---|---|---|
| `QuoteDepth1Indent` | `0.0` | `16.0` |
| `QuoteDepth2Indent` | `16.0` | `32.0` |
| `QuoteDepth3Indent` | `32.0` | `48.0` |

When using the `RichTextViewer` control, the control's styled-property defaults apply. The demo project sets all three explicitly to `16`, `32`, and `48` for a standard indented appearance. If you leave them at their control defaults, depth-1 lines are not indented, depth-2 lines indent by 16 px, and depth-3 lines indent by 32 px. When calling `DocumentRenderer.RenderLines` directly (bypassing the control), the `RenderOptions` defaults of `16`, `32`, and `48` apply instead.

```xml
<rtv:RichTextViewer QuoteDepth1Indent="16"
                    QuoteDepth2Indent="32"
                    QuoteDepth3Indent="48" />
```

---

## Extension Points

### `CustomDetectors`

| | |
|---|---|
| **Type** | `IReadOnlyList<ISpanDetector>` |
| **Default** | `[]` (empty) |

A list of custom span detectors applied after all built-in detection passes. Each detector receives only `SpanType.PlainText` spans; already-detected spans (hyperlinks, bold, etc.) are passed through unchanged. Detectors are applied in registration order — the output of each becomes the input to the next. See [custom-detectors.md](custom-detectors.md) for full details, contract rules, and a worked example.

```csharp
Viewer.CustomDetectors = [new TicketReferenceDetector()];
```

### `CustomRenderers`

| | |
|---|---|
| **Type** | `IReadOnlyList<ISpanRenderer>` |
| **Default** | `[]` (empty) |

A list of custom span renderers. When a renderer's `TargetType` matches a span's type, it is used instead of the built-in styling. The first registered renderer whose `TargetType` matches a given span wins; remaining renderers for the same type are skipped. See [custom-renderers.md](custom-renderers.md) for full details, contract rules, and a worked example.

```csharp
Viewer.CustomRenderers = [new GreenCodeRenderer()];
```

---

## Events

### `HyperlinkClicked`

Raised when the user clicks a hyperlink in the rendered content. The event argument is `HyperlinkClickedEventArgs`, which exposes the `Url` (the absolute URL that was activated) and a `Handled` flag.

Three usage patterns are supported:

- **No handler subscribed** — the library opens the URL in the system browser automatically.
- **Handler subscribed, `Handled` left `false`** — the handler runs first (e.g. to log the click or update visited state), then the library opens the URL in the system browser.
- **Handler subscribed, `Handled` set to `true`** — the library does not open the URL; the handler takes full responsibility.

```csharp
Viewer.HyperlinkClicked += (sender, e) =>
{
  // Log the click for analytics.
  _logger.LogInformation("Hyperlink clicked: {Url}", e.Url);

  if (e.Url.StartsWith("myapp://"))
  {
    // Handle deep-link internally.
    HandleDeepLink(e.Url);
    e.Handled = true; // Suppress default browser launch.
  }
  // If Handled is false, the library opens the URL in the system browser.
};
```

---

## License

`RichTextViewer.Avalonia` is released under the [GNU Affero General Public License v3.0](LICENSE).
