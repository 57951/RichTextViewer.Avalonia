using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using RichTextViewer.Avalonia.Controls;
using RichTextViewerControl = global::RichTextViewer.Avalonia.Controls.RichTextViewer;

namespace RichTextViewerDemo;

/// <summary>
/// The main demo window. Provides a live preview of <see cref="RichTextViewerControl"/>
/// alongside a text input area and feature-toggle checkboxes.
/// </summary>
public sealed partial class MainWindow : Window
{
  private const string SampleText = @"
This is a plain line of text.

> This is a quoted line at depth one.
>> This is a double-quoted line at depth two.
> >> An example of a triple-quoted line at depth three.

Visit https://avaloniaui.net for more information. Or email at: mailto:example@dev.com, nice?

This line has **bold** and *italic* and ***bold italic*** text.

This line has `code` contained within, and a little bit of ~~strikethrough~~ text.

Lorem ipsum dolor sit amet, consectetur adipiscing elit. Phasellus ultrices mi eu purus consectetur dapibus. Fusce ac lectus mi. In magna orci, bibendum eu sollicitudin in, rutrum et dolor. Mauris rutrum risus vitae mauris molestie vulputate sit amet ac odio. Suspendisse potenti. Proin tristique euismod fringilla. Vestibulum luctus, diam quis accumsan dapibus, purus nunc sodales ex, aliquam fringilla tellus nunc in erat. Proin porta quam non velit congue, vitae rhoncus sem rutrum. Suspendisse convallis bibendum massa, quis elementum lorem ultricies id. Nullam ut leo quis felis feugiat sagittis. Nam posuere, tortor sed efficitur dapibus, mauris nunc fringilla sapien, in tincidunt purus velit et enim. Donec ultrices dapibus ipsum vitae suscipit. Pellentesque lectus odio, commodo eu aliquam eget, fringilla nec magna. Pellentesque laoreet id tellus sed mattis.

>==================================================================<

Examples of Complex Quotations:


AG> Quote with initials at depth one.
> AG> Quote with initials at depth two.
AG> B> Mixed quote with initials and depth markers.


>  A> This is a quoted line with a single initial at depth two, note the double space.
> This is a quoted line at depth one, directly below the former.


pF>  This is a quoted line with multiple initials at depth one, note the double space after the quotation marker.


>  MP> This is a quoted line with double initials at depth two.
>
> Above is a quoted line with no content, but with a single depth marker.


>  >> Some mixed quote depth markers here. It is depth three.
>
>  MP> And this is depth two, with an empty depth one above.


-> Quote markers at depth one with a single dash beforehand.


->  RW> I think this quote marker was sent to torment software designers.
->   Actually, this one is probably worse. No context as to continuity.


Ni>> Depth two quote marker in a different style.
 fu> Followed by depth one quote marker.


 MP> Don't get confused when someone decides they need to <shrug>


pF>  >https://github.com/0xe25f/RichTextViewer.Avalonia
 pF>
 pF>  De> Be mindful of that hypertext link immediately attached to the quote marker.


> >  > Quotation markers indicating depth three.


>>> Quotation markers also indicating depth three.
> >> Quotation markers yet again indicating depth three, but with a different style.
> > > Quotation markers indicating depth three, with a different style yet again.
";

  private readonly TextBox _inputArea;
  private readonly CheckBox _enableHyperlinksCheck;
  private readonly CheckBox _enableMarkdownInlineCheck;
  private readonly CheckBox _enableDetectCodeCheck;
  private readonly CheckBox _enableDetectStrikethroughCheck;
  private readonly CheckBox _enableQuoteStylingCheck;
  private readonly CheckBox _wordWrapCheck;
  private readonly RichTextViewerControl _viewer;

  /// <summary>
  /// Initialises the main demo window and wires up all event handlers.
  /// </summary>
  public MainWindow()
  {
    InitializeComponent();

    _inputArea = this.FindControl<TextBox>("InputArea")!;
    _enableHyperlinksCheck = this.FindControl<CheckBox>("EnableHyperlinksCheck")!;
    _enableMarkdownInlineCheck = this.FindControl<CheckBox>("EnableMarkdownInlineCheck")!;
    _enableDetectCodeCheck = this.FindControl<CheckBox>("EnableDetectCodeCheck")!;
    _enableDetectStrikethroughCheck = this.FindControl<CheckBox>("EnableDetectStrikethroughCheck")!;
    _enableQuoteStylingCheck = this.FindControl<CheckBox>("EnableQuoteStylingCheck")!;
    _wordWrapCheck = this.FindControl<CheckBox>("WordWrapCheck")!;
    _viewer = this.FindControl<RichTextViewerControl>("Viewer")!;

    _inputArea.Text = SampleText;
    _viewer.Text = SampleText;
    // Demonstrate the AllowedUrlSchemes property by allowing "telnet:" links in
    // addition to the default schemes.
    _viewer.AllowedUrlSchemes = ["http", "https", "ftp", "mailto", "telnet"];

    // Enable detection of "dash quoting" style (e.g. -> Quote) as an alternative
    // to the standard > Quote style.
    _viewer.DetectDashQuoting = true;
    
     // Enable detection of initials-style quote markers such as AG> or pF>>,
     // and extraction of the initials into the ParsedLine.AuthorInitials
     // property.
    _viewer.DetectInitialsQuoting = true;
    
    // Keep initials in the quote text instead of stripping them out, which is
    // useful for preserving the original formatting. When disabled, initials
    // are stripped from the quote text and only.
    _viewer.KeepInitialsInQuoteText = true;

    _inputArea.TextChanged += OnInputAreaTextChanged;
    _enableHyperlinksCheck.IsCheckedChanged += OnEnableHyperlinksChanged;
    _enableMarkdownInlineCheck.IsCheckedChanged += OnEnableMarkdownInlineChanged;
    _enableDetectCodeCheck.IsCheckedChanged += OnEnableCodeInlineChanged;
    _enableDetectStrikethroughCheck.IsCheckedChanged += OnEnableDetectStrikethroughChanged;
    _enableQuoteStylingCheck.IsCheckedChanged += OnEnableQuoteStylingChanged;
    _wordWrapCheck.IsCheckedChanged += OnWordWrapChanged;
  }

  private void OnInputAreaTextChanged(object? sender, TextChangedEventArgs e)
  {
    _viewer.Text = _inputArea.Text ?? string.Empty;
  }

  private void OnEnableHyperlinksChanged(object? sender, RoutedEventArgs e)
  {
    _viewer.EnableHyperlinks = _enableHyperlinksCheck.IsChecked ?? true;
  }

  private void OnEnableMarkdownInlineChanged(object? sender, RoutedEventArgs e)
  {
    _viewer.EnableMarkdownInline = _enableMarkdownInlineCheck.IsChecked ?? true;
  }

  private void OnEnableCodeInlineChanged(object? sender, RoutedEventArgs e)
  {
    _viewer.DetectCode = _enableDetectCodeCheck.IsChecked ?? false;
  }

  private void OnEnableDetectStrikethroughChanged(object? sender, RoutedEventArgs e)
  {
    _viewer.DetectStrikethrough = _enableDetectStrikethroughCheck.IsChecked ?? false;
  }

  private void OnEnableQuoteStylingChanged(object? sender, RoutedEventArgs e)
  {
    _viewer.EnableQuoteStyling = _enableQuoteStylingCheck.IsChecked ?? true;
  }

  private void OnWordWrapChanged(object? sender, RoutedEventArgs e)
  {
    _viewer.WordWrap = _wordWrapCheck.IsChecked ?? true;
  }
}
