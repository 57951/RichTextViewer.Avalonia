using global::Avalonia.Controls.Documents;
using RichTextViewer.Avalonia.Model;
using RichTextViewer.Avalonia.Rendering;


namespace RichTextViewer.Avalonia;


/// <summary>
/// Defines the interface for custom span renderers that can be added to the rendering process via <see cref="RenderOptions.CustomRenderers"/>.
/// </summary>
/// <remarks>
/// Custom renderers are invoked for all <see cref="TextSpan"/> instances of their target <see cref="SpanType"/> after all built-in rendering passes. They are applied in the order
/// they are registered in <see cref="RenderOptions.CustomRenderers"/>; if multiple renderers target the same <see cref="SpanType"/>, they are applied sequentially in registration order.
/// </remarks>
public interface ISpanRenderer
{
  /// <summary>
  /// Gets the <see cref="SpanType"/> that this renderer targets. The renderer will be invoked for all <see cref="TextSpan"/> instances of this type after all built-in rendering passes.
  /// </summary>
  /// <value>The <see cref="SpanType"/> that this renderer targets.</value>
  /// <remarks>
  /// Custom renderers are invoked in the order they are registered in <see cref="RenderOptions.CustomRenderers"/>. If multiple renderers target the same <see cref="SpanType"/>, they are applied sequentially in registration order.
  /// <para>
  /// <see cref="SpanType.Hyperlink"/> is not a valid target type. Custom renderers
  /// whose <see cref="TargetType"/> is <see cref="SpanType.Hyperlink"/> are silently
  /// ignored — hyperlink spans are always rendered by the built-in hyperlink pipeline
  /// so that click handling and scheme validation remain intact.
  /// </para>
  /// </remarks>
  SpanType TargetType { get; }

  /// <summary>
  /// Renders a <see cref="TextSpan"/> of the specified type to an Avalonia <see cref="Run"/> with appropriate styling.
  /// </summary>
  /// <param name="span">The <see cref="TextSpan"/> to render.</param>
  /// <param name="options">The <see cref="RenderOptions"/> to use for rendering.</param>
  /// <returns>
  /// A <see cref="Run"/> representing the rendered span. The <c>Run</c> return type
  /// is enforced by the C# type system; returning any other <see cref="Inline"/>
  /// subtype is not possible through this interface.
  /// Note that the renderer's hit-testing logic reads <see cref="Run.Text"/>
  /// to accumulate character offsets for hyperlink click regions. Ensure that
  /// <see cref="Run.Text"/> reflects the display text of the span so that
  /// hyperlink positions on the same line are computed correctly.
  /// </returns>
  Run Render(TextSpan span, RenderOptions options);
}