# Getting Started

## Prerequisites

- **.NET 10** — the library targets `net10.0`; your consuming application must do the same or later.
- **Avalonia 12.x** — the library references `Avalonia` at `Version="12.0.0"`. If you are on Avalonia 11.x, use the **1.x** line of this package.
- No other runtime dependencies are required.

---

## Installation

Add the package to your project:

```bash
dotnet add package RichTextViewer.Avalonia
```

The control embeds its own default styles and works without any additional changes to `App.axaml`. No `StyleInclude` is required for basic usage — the demo project (`RichTextViewer.Avalonia.Demo`) uses the control this way and it works out of the box.

If you intend to override the library's named brush resource keys (such as `RichTextViewer.QuoteDepth1Brush`), you need to ensure the library's styles participate in the application's resource merge order. Add the following `StyleInclude` to your `App.axaml`:

```xml
<Application.Styles>
  <FluentTheme />
  <StyleInclude Source="avares://RichTextViewer.Avalonia/Styles/Styles.axaml" />
</Application.Styles>
```

See [theming.md](theming.md) for the full story on resource key overrides and dark-theme support.

---

## Adding the Control in XAML

Declare the XML namespace alias and place the control in your window or user control:

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:rtv="clr-namespace:RichTextViewer.Avalonia.Controls;assembly=RichTextViewer.Avalonia"
        x:Class="MyApp.MainWindow"
        Title="My App">

  <rtv:RichTextViewer x:Name="Viewer"
                      Text="{Binding MessageText}"
                      Padding="8" />

</Window>
```

`Text` binds to a view-model property of type `string`. Any change to the bound property triggers a re-parse and re-render.

---

## Adding the Control in Code

The equivalent in C# code-behind:

```csharp
using RichTextViewer.Avalonia.Controls;

RichTextViewer viewer = new RichTextViewer
{
  Text = "Hello, **world**! Visit https://avaloniaui.net",
  Padding = new Thickness(8)
};

// Add to a panel or layout container
MyPanel.Children.Add(viewer);
```

---

## Setting Text Programmatically

Assign any `string` value to the `Text` property at any time. The control re-parses and re-renders synchronously on the UI thread:

```csharp
Viewer.Text = "New content with a https://example.com hyperlink.";
```

To scroll back to the top after updating the content, call `ScrollToTop()`:

```csharp
Viewer.Text = updatedContent;
Viewer.ScrollToTop();
```

`ScrollToTop()` can also be called before the control's first layout pass; the scroll is deferred and executed automatically once the internal `ScrollViewer` is attached.

---

## Demo Project

`RichTextViewer.Avalonia.Demo` is a fully wired runnable application that covers all features of the control — inline Markdown, multi-level quote styling, hyperlinks, inline code, strikethrough, and feature-toggle checkboxes. It is the recommended reference for understanding how all properties interact at runtime. The sample text embedded in `MainWindow.axaml.cs` exercises a wide range of real-world input patterns including initials-style and dash-prefix quote markers.

---

## License

`RichTextViewer.Avalonia` is released under the [GNU Affero General Public License v3.0](LICENSE).
