# Custom Renderers

## What a Custom Renderer Is

A custom renderer is a class that implements `ISpanRenderer`. It plugs into the rendering pipeline to apply custom visual styling to any `SpanType` — for example, applying a distinctive colour to inline code spans, or rendering bold text in a particular brand font. When a registered renderer's `TargetType` matches a span's type, it is used in place of the built-in styling for that span type.

---

## The Interface

```csharp
using global::Avalonia.Controls.Documents;
using RichTextViewer.Avalonia.Model;
using RichTextViewer.Avalonia.Rendering;


namespace RichTextViewer.Avalonia;


/// <summary>
/// Defines the interface for custom span renderers that can be added to the rendering
/// process via <see cref="RenderOptions.CustomRenderers"/>.
/// </summary>
/// <remarks>
/// Custom renderers are invoked for all <see cref="TextSpan"/> instances of their
/// target <see cref="SpanType"/> after all built-in rendering passes. They are applied
/// in the order they are registered in <see cref="RenderOptions.CustomRenderers"/>; if
/// multiple renderers target the same <see cref="SpanType"/>, they are applied
/// sequentially in registration order.
/// </remarks>
public interface ISpanRenderer
{
  /// <summary>
  /// Gets the <see cref="SpanType"/> that this renderer targets. The renderer will be
  /// invoked for all <see cref="TextSpan"/> instances of this type after all built-in
  /// rendering passes.
  /// </summary>
  /// <value>The <see cref="SpanType"/> that this renderer targets.</value>
  /// <remarks>
  /// Custom renderers are invoked in the order they are registered in
  /// <see cref="RenderOptions.CustomRenderers"/>. If multiple renderers target the
  /// same <see cref="SpanType"/>, they are applied sequentially in registration
  /// order.
  /// <para>
  /// <see cref="SpanType.Hyperlink"/> is not a valid target type. Custom renderers
  /// whose <see cref="TargetType"/> is <see cref="SpanType.Hyperlink"/> are silently
  /// ignored — hyperlink spans are always rendered by the built-in hyperlink
  /// pipeline so that click handling and scheme validation remain intact.
  /// </para>
  /// </remarks>
  SpanType TargetType { get; }

  /// <summary>
  /// Renders a <see cref="TextSpan"/> of the specified type to an Avalonia
  /// <see cref="Run"/> with appropriate styling.
  /// </summary>
  /// <param name="span">The <see cref="TextSpan"/> to render.</param>
  /// <param name="options">The <see cref="RenderOptions"/> to use for rendering.</param>
  /// <returns>
  /// A <see cref="Run"/> representing the rendered span. The <c>Run</c> return
  /// type is enforced by the C# type system; returning any other <see cref="Inline"/>
  /// subtype is not possible through this interface.
  /// Note that the renderer's hit-testing logic reads <see cref="Run.Text"/>
  /// to accumulate character offsets for hyperlink click regions. Ensure that
  /// <see cref="Run.Text"/> reflects the display text of the span so that
  /// hyperlink positions on the same line are computed correctly.
  /// </returns>
  Run Render(TextSpan span, RenderOptions options);
}
```

---

## Contract Rules

A correct `ISpanRenderer` implementation must follow these rules:

1. **Must return a `Run` instance** — the return type is enforced by C#. Returning `null` is a contract violation; the library falls back to built-in styling and emits a debug trace, but this behaviour must not be relied upon.

2. **`Run.Text` must reflect the display text of the span** — the rendering pipeline reads `Run.Text` to accumulate character offsets for hyperlink click regions on the same line. If `Run.Text` is `null` or differs in length from `span.Text`, hyperlink hit-test positions on that line will be miscalculated, causing click events to fire on the wrong links.

3. **`SpanType.Hyperlink` is not a valid `TargetType`** — registering a renderer with `TargetType = SpanType.Hyperlink` is silently ignored. Hyperlink spans are always rendered by the built-in hyperlink pipeline so that click handling, scheme validation, and visited-state colouring remain intact and cannot be bypassed.

4. **First registered renderer wins** — when multiple renderers are registered and more than one has the same `TargetType`, the first in registration order is used. Remaining renderers for the same type are skipped for that span.

5. **A null return is a contract violation** — `Render()` must never return `null`. If it does, the library falls back to built-in styling and emits a `Debug.WriteLine` trace. This fallback exists as a last-resort safeguard and must not be relied upon in production code.

---

## Registration

### In XAML

```xml
<rtv:RichTextViewer x:Name="Viewer">
  <rtv:RichTextViewer.CustomRenderers>
    <local:GreenCodeRenderer />
  </rtv:RichTextViewer.CustomRenderers>
</rtv:RichTextViewer>
```

### In C#

```csharp
using RichTextViewer.Avalonia.Controls;

Viewer.CustomRenderers = [new GreenCodeRenderer()];
```

To register multiple renderers:

```csharp
Viewer.CustomRenderers = [new GreenCodeRenderer(), new OrangeBoldRenderer()];
```

---

## Worked Example: Custom Inline Code Renderer

The following renderer applies a custom foreground colour and italic font style to `SpanType.Code` spans in place of the built-in monospace rendering.

```csharp
using global::Avalonia.Controls.Documents;
using global::Avalonia.Media;
using RichTextViewer.Avalonia;
using RichTextViewer.Avalonia.Model;
using RichTextViewer.Avalonia.Rendering;

namespace MyApp;

/// <summary>
/// Renders inline code spans in a dark-green foreground with italic styling.
/// </summary>
public sealed class GreenCodeRenderer : ISpanRenderer
{
  public SpanType TargetType => SpanType.Code;

  public Run Render(TextSpan span, RenderOptions options)
  {
    return new Run
    {
      Text       = span.Text,
      Foreground = Brushes.DarkGreen,
      FontStyle  = FontStyle.Italic,
      FontFamily = options.MonospaceFontFamily,
    };
  }
}
```

Register the renderer on the control:

```csharp
using RichTextViewer.Avalonia.Controls;

Viewer.CustomRenderers = [new GreenCodeRenderer()];
```

With this renderer registered, any `` `code` `` span in the input renders in dark green italics using the `MonospaceFontFamily` configured on the control, rather than the built-in monospace styling.

---

## License

`RichTextViewer.Avalonia` is released under the [GNU Affero General Public License v3.0](LICENSE).
