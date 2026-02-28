using Avalonia;

namespace RichTextViewerDemo;

/// <summary>
/// Application entry point.
/// </summary>
internal static class Program
{
  /// <summary>
  /// The main entry point for the demo application.
  /// </summary>
  [STAThread]
  public static void Main(string[] args) =>
    BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

  /// <summary>
  /// Builds and configures the Avalonia application.
  /// </summary>
  public static AppBuilder BuildAvaloniaApp() =>
    AppBuilder.Configure<App>()
      .UsePlatformDetect()
      .LogToTrace();
}
