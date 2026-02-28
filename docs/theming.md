# Theming

## How Theming Works

When the `RichTextViewer` control renders, it resolves its named brush resource keys from the host application's Avalonia resource tree using `TryFindResource`. The host application's resource dictionary is searched first; the library's own built-in defaults are used only when no override is found. This means any consuming application can change the control's colour scheme by declaring a resource with the same key in its own `App.axaml` or `ResourceDictionary` — no subclassing or property bindings are required.

For these overrides to be found by the control's `TryFindResource` lookup, the library's default styles must be present in the application's style merge order. Add the following `StyleInclude` to `App.axaml`:

```xml
<Application.Styles>
  <FluentTheme />
  <StyleInclude Source="avares://RichTextViewer.Avalonia/Styles/Styles.axaml" />
</Application.Styles>
```

If you do not add this `StyleInclude`, the control falls back to its hard-coded brush values and your resource overrides will not take effect.

---

## Resource Key Reference

| Key | Default (light theme) | Purpose |
|---|---|---|
| `RichTextViewer.QuoteDepth1Brush` | `#2E7D32` | Foreground colour and left-bar colour for lines at quote depth 1 |
| `RichTextViewer.QuoteDepth2Brush` | `#1565C0` | Foreground colour and left-bar colour for lines at quote depth 2 |
| `RichTextViewer.QuoteDepth3Brush` | `#546E7A` | Foreground colour and left-bar colour for lines at quote depth 3 |
| `RichTextViewer.HyperlinkBrush` | `#1976D2` | Foreground colour for hyperlink spans (when resolved from resources) |
| `RichTextViewer.HighlightBrush` | `#FFEB3B` | Background colour for find-match highlight runs |
| `RichTextViewer.HighlightForegroundBrush` | `#000000` | Foreground colour for find-match highlight runs |

> Note: `RichTextViewer.HyperlinkBrush` as a resource key is distinct from the `HyperlinkBrush` styled property on the control. The property (defaulting to `Brushes.RoyalBlue`) is always used; the resource key is provided for applications that prefer to manage hyperlink colour through their resource dictionary rather than setting the property directly.

---

## Overriding a Brush

To override `RichTextViewer.QuoteDepth1Brush`, declare a `SolidColorBrush` with the same key in your `App.axaml` resource dictionary, before or after the `StyleInclude`:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="MyApp.App"
             RequestedThemeVariant="Default">
  <Application.Styles>
    <FluentTheme />
    <StyleInclude Source="avares://RichTextViewer.Avalonia/Styles/Styles.axaml" />
  </Application.Styles>

  <Application.Resources>
    <SolidColorBrush x:Key="RichTextViewer.QuoteDepth1Brush" Color="#8B0000" />
  </Application.Resources>
</Application>
```

All six keys follow the same pattern.

---

## Dark Theme Support

Avalonia's `ThemeVariant`-aware resource dictionaries let you provide different brush values for light and dark themes without any control-side logic. Wrap your overrides in a `ResourceDictionary` with separate `ResourceDictionary.ThemeDictionaries` entries:

```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.ThemeDictionaries>

      <ResourceDictionary x:Key="Light">
        <SolidColorBrush x:Key="RichTextViewer.QuoteDepth1Brush" Color="#2E7D32" />
        <SolidColorBrush x:Key="RichTextViewer.HighlightBrush"   Color="#FFEB3B" />
      </ResourceDictionary>

      <ResourceDictionary x:Key="Dark">
        <SolidColorBrush x:Key="RichTextViewer.QuoteDepth1Brush" Color="#66BB6A" />
        <SolidColorBrush x:Key="RichTextViewer.HighlightBrush"   Color="#F57F17" />
      </ResourceDictionary>

    </ResourceDictionary.ThemeDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

The control uses `ActualThemeVariant` when calling `TryFindResource`, so the appropriate theme dictionary entry is selected automatically as the user switches themes at runtime.

---

## The `RichTextViewerQuoteBar` Style Class

The left border bar rendered alongside each quoted line is a `Border` element carrying the CSS class `RichTextViewerQuoteBar`. You can target this class in your own style rules to override its thickness and padding:

```xml
<Application.Styles>
  <FluentTheme />
  <StyleInclude Source="avares://RichTextViewer.Avalonia/Styles/Styles.axaml" />

  <Style Selector="Border.RichTextViewerQuoteBar">
    <Setter Property="BorderThickness" Value="4,0,0,0" />
    <Setter Property="Padding"         Value="10,0,0,0" />
  </Style>
</Application.Styles>
```

The library's built-in defaults are `BorderThickness="3,0,0,0"` and `Padding="6,0,0,0"`. Your override replaces these values for all quoted lines in the application. The bar colour itself is controlled by the `RichTextViewer.QuoteDepth{N}Brush` resource keys (N = 1–3) and not by this style class.

---

## Named Font Properties

Font families for the control are set via the `MessageFontFamily` and `MonospaceFontFamily` properties directly on the `RichTextViewer` element, not via resource keys. There are no font resource keys provided by the library. See [configuration.md](configuration.md) for the property defaults and usage examples.

---

## License

`RichTextViewer.Avalonia` is released under the [GNU Affero General Public License v3.0](LICENSE).
