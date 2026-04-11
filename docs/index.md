# RichTextViewer.Avalonia Documentation

`RichTextViewer.Avalonia` is a read-only rich text viewer control for Avalonia 12.x applications targeting .NET 10. It transforms plain text into a formatted display with clickable hyperlinks, inline Markdown styling, multi-level quote colouring, and find-and-highlight — all as a drop-in replacement for a read-only `TextBox`.

## Topics

| Topic | Description |
|---|---|
| [Getting Started](getting-started.md) | Prerequisites, NuGet installation, adding the control to a window in XAML and C#, and a pointer to the demo project |
| [Configuration](configuration.md) | Every public property on `RichTextViewer` and the supporting option types, including types, defaults, and one-line examples |
| [Custom Detectors](custom-detectors.md) | How to implement `ISpanDetector` to detect domain-specific syntax not handled by the built-in parsing pipeline |
| [Custom Renderers](custom-renderers.md) | How to implement `ISpanRenderer` to apply custom styling to any `SpanType` produced by the parsing pipeline |
| [Theming](theming.md) | Overriding the six named brush resource keys, dark-theme support via `ThemeVariant`, and styling the `RichTextViewerQuoteBar` class |
| [Find](find.md) | How `FindTerm` drives case-insensitive, debounced highlight search, including the cross-span matching limitation |
| [Security](security.md) | The scheme allowlist, the unconditional blocklist, `mailto:` detection behaviour, and the custom-detector misdirection hazard |
| [Known Limitations](known-limitations.md) | Deliberate design constraints — cross-span find, touch-tap timing, preformatted/quote conflict, synchronous rendering, and more |

---

## Demo Project

`RichTextViewer.Avalonia.Demo` is a complete runnable example that exercises all major features of the control, including inline Markdown, multi-level quote styling, hyperlinks, and the feature-toggle checkboxes. It is the recommended starting point for understanding how the control behaves in practice.

---

## License

`RichTextViewer.Avalonia` is released under the [GNU Affero General Public License v3.0](LICENSE).
