namespace RichTextViewer.Avalonia.Controls;

/// <summary>
/// Provides data for the <see cref="RichTextViewer.HyperlinkClicked"/> event.
/// </summary>
public sealed class HyperlinkClickedEventArgs : EventArgs
{
  /// <summary>
  /// Initialises a new instance of <see cref="HyperlinkClickedEventArgs"/> with the
  /// specified URL.
  /// </summary>
  /// <param name="url">The absolute URL that was activated by the user.</param>
  public HyperlinkClickedEventArgs(string url)
  {
    Url = url;
  }

  /// <summary>
  /// Gets the absolute URL that was activated by the user.
  /// </summary>
  public string Url { get; }

  /// <summary>
  /// Gets or sets a value indicating whether the hyperlink activation has been handled
  /// by the subscriber. When <see langword="true"/>, the default browser-launch behaviour
  /// is suppressed. When <see langword="false"/> (the default), the library opens the URL
  /// via the system browser after the event handler returns.
  /// </summary>
  public bool Handled { get; set; } = false;
}
