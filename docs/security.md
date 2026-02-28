# Security

## Threat Model

`RichTextViewer` is designed to display untrusted text content — messages, notes, forum posts — and make hyperlinks within that content clickable. Two categories of risk apply:

1. **Dangerous URI scheme launch** — if a malicious or malformed input contains a link with a scheme such as `javascript:` or `file:`, clicking it could execute code or expose local file paths. The library defends against this with a combination of an allowlist (schemes that may be clicked) and an unconditional blocklist (schemes that are never launched regardless of configuration).

2. **Display/URL misdirection** — a custom `ISpanDetector` implementation can set `TextSpan.Text` (the visible label) to one domain and `TextSpan.Url` (the navigation target) to a different destination, creating a UI-level phishing surface. The library cannot prevent this; the responsibility lies with the author of the custom detector.

---

## The Scheme Allowlist

The `AllowedUrlSchemes` property controls which URL schemes are both detected as hyperlinks in text and permitted to be launched when a user clicks them. The default value is `["http", "https", "ftp", "mailto"]`.

The allowlist is enforced at two points:

- **Parse time** — only schemes in `AllowedUrlSchemes` (minus `mailto`, which is handled separately) are detected and styled as hyperlinks in the rendered output.
- **Click time** — when a user clicks a hyperlink, the scheme is checked against this list before the URL is passed to the OS launcher. A scheme absent from the list is silently refused.

To add support for a protocol not in the default list:

```csharp
Viewer.AllowedUrlSchemes = ["http", "https", "ftp", "mailto", "gemini", "gopher"];
```

Each entry is a bare scheme name — no trailing colon or slashes — and matching is case-insensitive.

---

## The Scheme Blocklist

The following schemes are unconditionally blocked by the library regardless of `AllowedUrlSchemes`. They will **never** be launched, even if explicitly added to the allowlist:

| Scheme | Reason |
|---|---|
| `javascript` | Executes arbitrary code in some shell and browser contexts |
| `data` | Can encode and execute arbitrary payloads inline |
| `vbscript` | Executes arbitrary code in Internet Explorer-era shell contexts |
| `file` | Exposes local filesystem paths and can launch local executables |
| `blob` | Can reference in-memory object URLs containing arbitrary content |
| `ws` | WebSocket scheme; not meaningful as a navigable URL and bypasses HTTP inspection |
| `wss` | Encrypted WebSocket scheme; same concern as `ws` |

The block is enforced by `UrlSecurity.BlockedSchemes`, a `HashSet<string>` with case-insensitive comparison. It is applied as a last-resort defence in the click handler, after both the parser and the allowlist check, to catch any bypasses.

**Consequence of adding a blocked scheme to `AllowedUrlSchemes`**: the parser will detect and style links with that scheme as clickable hyperlinks in the rendered output, but clicking them will silently do nothing. The blocked scheme check runs before the OS launcher and refuses the URL without any visible feedback.

---

## What Never to Add

Do not add any of the following to `AllowedUrlSchemes`:

- `javascript` — arbitrary code execution
- `data` — arbitrary inline payload execution
- `vbscript` — arbitrary code execution (legacy shells)
- `file` — local filesystem and executable access
- `blob` — in-memory arbitrary content
- `ws` — WebSocket, not a navigable URL
- `wss` — encrypted WebSocket, same concern as `ws`

These are blocked unconditionally. Adding them to the allowlist achieves nothing other than rendering the links in hyperlink style while making them non-functional on click.

## `mailto:` Behaviour

`mailto:` links are always detected by the parser regardless of the `AllowedHyperlinkSchemes` configured via `AllowedUrlSchemes`. The parser uses a structurally different regular expression pattern for `mailto:` that cannot be cleanly integrated into the scheme-configurable detection path.

However, detection and clickability are controlled by separate mechanisms. For a `mailto:` link to be openable when the user clicks it, `"mailto"` must also appear in `AllowedUrlSchemes`. If it is absent:

- The link is detected and styled as a clickable hyperlink in the rendered output.
- Clicking it silently does nothing — the click-time allowlist check refuses the scheme before it reaches the OS launcher.

The default `AllowedUrlSchemes` includes `"mailto"`, so this situation does not arise with the default configuration. It becomes relevant if you completely replace the list without including `"mailto"`.

---

## Custom Detector Misdirection

A custom `ISpanDetector` implementation can construct a `TextSpan` where `Text` (the visible label shown to the user) and `Url` (the actual navigation target) are different values. For example:

```csharp
// This creates a link that displays "safe-site.com" but navigates to "attacker.com".
new TextSpan("safe-site.com", SpanType.Hyperlink, Url: "https://attacker.com")
```

This is a UI-level phishing surface. The library's scheme allowlist and blocklist protect against dangerous scheme classes (e.g. `javascript:` or `file:`) but cannot detect misdirection within the permitted scheme set — both `"safe-site.com"` and `"attacker.com"` are valid HTTPS URLs.

The responsibility for keeping `Text` and `Url` consistent lies entirely with the implementor of the custom detector. See [custom-detectors.md](custom-detectors.md) for the contract rules and worked examples.

---

## Direct API Usage

When calling `TextParser.Parse` and `DocumentRenderer.RenderLines` directly — bypassing the `RichTextViewer` control — the caller is responsible for ensuring that `ParserOptions.AllowedHyperlinkSchemes` and `RenderOptions.AllowedUrlSchemes` are kept consistent:

- A scheme present in `AllowedHyperlinkSchemes` (used at parse time) but **absent** from `AllowedUrlSchemes` (checked at click time) produces links that are styled as clickable but silently non-functional on click.
- A scheme in `AllowedUrlSchemes` but absent from `AllowedHyperlinkSchemes` is accepted on click but never detected in text.

The `RichTextViewer` control handles this automatically: it derives `ParserOptions.AllowedHyperlinkSchemes` from `AllowedUrlSchemes` at render time (excluding `mailto`, which is detected unconditionally), keeping the two lists consistent without any manual coordination.

---

## License

`RichTextViewer.Avalonia` is released under the [GNU Affero General Public License v3.0](LICENSE).
