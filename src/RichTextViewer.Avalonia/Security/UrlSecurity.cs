namespace RichTextViewer.Avalonia.Security;


/// <summary>
/// Provides security-related functionality for URLs used in the RichTextViewer control.
/// </summary>
internal static class UrlSecurity
{
  /// <summary>
  /// A blocklist of URL schemes that are not rendered as hyperlinks and are not clickable,
  /// even if they are present in the input text and match a custom renderer's TargetType.
  /// This is a defence-in-depth measure to mitigate the risk of malicious input containing
  /// hyperlinks with dangerous schemes that the parser fails to detect or that a custom
  /// renderer explicitly allows by returning a Run with a HyperlinkBrush. The blocklist is
  /// applied uniformly to all hyperlinks regardless of origin, style, or renderer, and is
  /// case-insensitive to catch mixed-case obfuscation.
  /// </summary>
  internal static readonly HashSet<string> BlockedSchemes =
    new(StringComparer.OrdinalIgnoreCase)
    {
      "javascript",
      "data",
      "vbscript",
      "file",
      "blob",
      "ws",
      "wss"
    };
}