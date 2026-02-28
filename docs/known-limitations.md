# Known Limitations

These are deliberate design constraints, not oversights. Each section describes what the limitation is, the design decision behind it, and a workaround where one exists.

## 1. Cross-Span Find Matching

**Limitation** — A search term whose characters straddle a span boundary introduced by inline Markdown parsing will not be matched by `FindTerm`. For example, if `"boldword"` is the search term and the source text contains `"**bold**word"`, the Markdown parser splits this into a `Bold` span (`"bold"`) and a `PlainText` span (`"word"`). `FindService` searches each `TextSpan` independently, so no single span contains the complete string `"boldword"` and no match is produced.

**Design decision** — Keeping `FindService` stateless and span-indexed avoids a full merged-text reconstruction pass on every render. The service iterates each span's `Text` directly and records character offsets within that span. This is fast, allocation-light, and produces results in a form the renderer can consume without additional mapping. Reconstructing a merged string, searching it, and then mapping offsets back to span indices would add complexity and allocation proportional to document size on every find-debounce cycle.

**Workaround** — Avoid search terms that are expected to straddle Markdown-formatted boundaries. If the input text is under your control, prefer plain text for content you expect users to search.

---

## 2. First-Tap Touch Discard

**Limitation** — On touchscreen devices, the first tap on a hyperlink **may** be silently discarded if the Avalonia layout for the `SelectableTextBlock` containing the link has not yet completed its first measurement pass when the tap arrives. A second tap always succeeds.

**Design decision** — Deferring layout-dependent hit-testing to a post-layout retry would require queuing pointer activation events and introducing statefulness into the pointer event handler. The control is designed to be stateless between renders; introducing an activation queue conflicts with that constraint and adds failure modes around queue lifetime and disposal.

**Workaround** — None. Research indicates this is an inherent Avalonia layout-timing constraint. It affects only the very first interaction with a newly rendered control instance and does not recur.

---

## 3. `DetectPreformatted` and `EnableQuoteStyling` Conflict

**Limitation** — When both `DetectPreformatted` and `EnableQuoteStyling` are enabled simultaneously, a line beginning with a single space followed immediately by `>` (e.g. `" > quoted text"`) is classified as `LineType.Preformatted` rather than as a quoted line. Preformatted detection runs before quote detection in the parsing pipeline; once a line is classified as preformatted, quote detection does not re-examine it.

**Design decision** — The two features target different content conventions. `DetectPreformatted` implements the Gopher convention for preformatted lines (leading single space). `EnableQuoteStyling` implements the email/BBS convention for quoted text (leading `>`). These protocols do not overlap in practice, and handling the intersection case would require a heuristic with no clear correct answer. The two flags are not designed to be used together.

**Workaround** — Do not enable both flags simultaneously. Use `EnableQuoteStyling` for message-style content and `DetectPreformatted` for markdown-style content, but not both at the same time.

---

## 4. `SpanType.Hyperlink` Custom Renderers Are Silently Ignored

**Limitation** — Registering an `ISpanRenderer` whose `TargetType` is `SpanType.Hyperlink` has no effect. The renderer is silently skipped and the hyperlink span is rendered by the built-in pipeline.

**Design decision** — Hyperlink rendering handles click registration, scheme validation (allowlist and blocklist enforcement), visited-state colouring, and cursor changes — all tightly integrated with `DocumentRenderer`. Allowing a custom renderer to replace this pipeline would require it to replicate or hook into those behaviours, creating a surface for click handling to be bypassed or broken by accident. The built-in hyperlink renderer is not extensible by design.

**Workaround** — To change hyperlink appearance, use the `HyperlinkBrush`, `VisitedHyperlinkBrush`, and `UnderlineHyperlinks` properties, or override the `RichTextViewer.HyperlinkBrush` resource key via the theming mechanism.

---

## 5. `mailto:` Always Detected

**Limitation** — `mailto:` links are always detected and styled as hyperlinks regardless of the `AllowedUrlSchemes` (which maps to `ParserOptions.AllowedHyperlinkSchemes` at the parser level). The control exposes no flag to disable `mailto:` detection specifically.

**Design decision** — `mailto:` uses a structurally different regular expression pattern that cannot be cleanly integrated into the scheme-configurable detection path. The scheme-configurable detector matches URLs using a prefix pattern based on the scheme list; `mailto:` addresses follow the `user@domain` structure and are detected by a separate pattern. Merging the two would complicate the regex without a meaningful benefit for the overwhelming majority of use cases.

**Workaround** — If `"mailto"` is absent from `AllowedUrlSchemes`, detected `mailto:` links are styled as clickable hyperlinks but silently do nothing when clicked. If you need `mailto:` links to render as plain text, disable `EnableHyperlinks` entirely (which also disables HTTP/HTTPS/FTP detection).

---

## 6. Synchronous Rendering on the UI Thread

**Limitation** — Parsing and rendering are performed synchronously on the Avalonia UI thread when any rendering property changes. Very large inputs — beyond approximately 500 KB or 10,000 lines — may cause a perceptible UI freeze on modest hardware. There is no background or incremental rendering path.

**Design decision** — The library targets message display: emails, forum posts, chat messages, BBS boards. Inputs in these contexts are expected to be bounded in size. Adding async rendering would require managing cancellation, partial display states, and synchronisation between render cycles, substantially increasing the complexity of the control for a use case it is not designed to serve.

**Workaround** — Truncate or page large inputs before assigning them to the `Text` property. For example, limit displayed content to the most recent N lines or the first M characters, and load more on demand.

---

## 7. Cross-Span Search Terms and Inline Markdown

**Limitation** — A search term that matches a sequence of characters present in the source text but that sequence is split across adjacent `TextSpan` instances by Markdown detection will not be highlighted. This applies even when the user has not intentionally formatted the text. For example, if the source contains `"**sale**price"` and the user searches for `"saleprice"`, no highlight is produced because `"sale"` is in a `Bold` span and `"price"` is in a `PlainText` span.

**Design decision** — This is the same root cause as limitation 1 (cross-span find matching), stated separately because it can arise from Markdown patterns in the source text without any explicit formatting intent from the author. The design rationale is identical: `FindService` is stateless and span-indexed; per-span independent search avoids merged-text reconstruction on every render cycle.

**Workaround** — If the input text is under your control, avoid Markdown markup adjacent to searchable keywords. If the input is untrusted, the affected cases (terms that exactly straddle a Markdown-induced boundary) are rare in practice.

---

## License

`RichTextViewer.Avalonia` is released under the [GNU Affero General Public License v3.0](LICENSE).
