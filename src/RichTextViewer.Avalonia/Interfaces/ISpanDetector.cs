namespace RichTextViewer.Avalonia;


using RichTextViewer.Avalonia.Model;


/// <summary>
/// Defines the interface for custom span detectors that can be added to the parsing process
/// via <see cref="RichTextViewer.Avalonia.Parsing.ParserOptions.CustomDetectors"/>.
/// </summary>
/// <remarks>
/// Custom detectors are invoked for all plain-text spans after all built-in detection passes.
/// They are applied in the order they are registered in
/// <see cref="RichTextViewer.Avalonia.Parsing.ParserOptions.CustomDetectors"/>; if multiple
/// detectors target the same text, they are applied sequentially in registration order.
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