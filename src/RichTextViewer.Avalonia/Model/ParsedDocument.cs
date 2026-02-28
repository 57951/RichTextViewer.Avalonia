namespace RichTextViewer.Avalonia.Model;

/// <summary>
/// Represents an immutable, fully-parsed document produced by <c>Parsing.TextParser</c>.
/// Carries the complete ordered collection of parsed lines together with the
/// original raw source text that was used to produce them.
/// </summary>
/// <param name="Lines">
/// The ordered, read-only list of <see cref="ParsedLine"/> instances representing
/// every line in the document, including blank lines.
/// </param>
/// <param name="RawText">
/// The original, unmodified source text that was supplied to the parser.
/// </param>
public sealed record ParsedDocument(
  IReadOnlyList<ParsedLine> Lines,
  string RawText);
