# Find

## How Find Works

Setting the `FindTerm` property on `RichTextViewer` triggers a case-insensitive search across all rendered lines. Every occurrence of the term is highlighted in the output. Matching is performed using `StringComparison.OrdinalIgnoreCase`, so it is accent-sensitive but not case-sensitive.

`FindTerm` changes are debounced by **150ms** before the re-render fires. This means rapid keystrokes — such as a user typing in a connected search box — do not produce a render on every character; only the value present 150ms after the last change is used. Direct assignments from code trigger the same debounce cycle.

`SpanType.Hyperlink` spans are excluded from the search. `LineType.Preformatted` lines are also excluded from the search; their content is rendered as a single unbreakable run and cannot be split for highlight display.

---

## Highlight Appearance

Highlighted runs are styled using two named brush resource keys:

| Resource key | Default | Purpose |
|---|---|---|
| `RichTextViewer.HighlightBrush` | `#FFEB3B` | Background colour of matched text |
| `RichTextViewer.HighlightForegroundBrush` | `#000000` | Foreground colour of matched text |

Both keys can be overridden in the host application's resource dictionary. See [theming.md](theming.md) for instructions on overriding resource keys.

---

## Clearing the Find Term

Set `FindTerm` to `null` or an empty string to remove all highlights:

```csharp
Viewer.FindTerm = null;
// or:
Viewer.FindTerm = string.Empty;
```

---

## Binding `FindTerm` to a Search Box

The standard pattern is to bind `FindTerm` to a `TextBox`. Because of the built-in debounce, no additional timer or throttle is needed in the view-model:

```csharp
using global::Avalonia.Controls;
using RichTextViewer.Avalonia.Controls;

// In code-behind, wire the TextBox.TextChanged event:
SearchBox.TextChanged += (sender, e) =>
{
  Viewer.FindTerm = SearchBox.Text;
};
```

Or in XAML using a binding:

```xml
<TextBox x:Name="SearchBox"
         Watermark="Search…" />

<rtv:RichTextViewer x:Name="Viewer"
                    FindTerm="{Binding #SearchBox.Text}" />
```

---

## Known Limitation: Cross-Span Matching

Search terms whose characters straddle a span boundary introduced by inline Markdown parsing will not be matched.

Each `TextSpan` is searched independently by `FindService`. A search term that begins in one span and ends in an adjacent span — for example, a term whose characters cross a `**bold**` boundary — will not produce a match, even though the characters are visually adjacent in the rendered output.

This means input such as `"**bold**word"` (where Markdown detection splits it into a `Bold` span containing `"bold"` and a `PlainText` span containing `"word"`) will not match a search for `"boldword"` or `"d**w"`, because no single span contains the complete term.

The design choice here is deliberate: keeping `FindService` stateless and span-indexed avoids a full merged-text reconstruction pass on every render. The service iterates each span's `Text` independently and records character offsets within that span. This is fast and predictable, but the boundary condition is an inherent consequence.

The same root cause applies when two adjacent plain-text spans result from any detection pass — not only Markdown. See [known-limitations.md](known-limitations.md) for the full catalogue of limitations.

---

## License

`RichTextViewer.Avalonia` is released under the [GNU Affero General Public License v3.0](LICENSE).
