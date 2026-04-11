# Changelog

All notable changes to **RichTextViewer.Avalonia** are documented here.

---

## [2.0.0] — 2026-04-11

### Breaking change — Avalonia 12 target

This release retargets the library to **Avalonia 12.0.0**. Consumers on Avalonia 11.x should
continue using the **1.x** line.

### Fixed

- **`System.MissingMethodException` on clipboard operations** (`Ctrl+C` / context-menu Copy).
  In Avalonia 12, `IClipboard.SetTextAsync(string)` was removed from the interface and is now
  provided exclusively as an extension method on `IClipboard` via
  `Avalonia.Input.Platform.ClipboardExtensions.SetTextAsync`. Binaries compiled against the
  Avalonia 11 interface definition threw `Method not found` at runtime on the Avalonia 12
  runtime. The fix adds `using Avalonia.Input.Platform;` to `RichTextViewer.axaml.cs` so the
  two `SetTextAsync` call-sites resolve to the extension method at compile time.

### Changed

- `src/RichTextViewer.Avalonia/RichTextViewer.Avalonia.csproj`: `Avalonia` dependency updated
  from `11.*` to `12.0.0`.
- `demo/RichTextViewer.Avalonia.Demo/RichTextViewer.Avalonia.Demo.csproj`: all Avalonia
  packages (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`) updated to `12.0.0`.
- `tests/RichTextViewer.Avalonia.Tests/RichTextViewer.Avalonia.Tests.csproj`:
  `Avalonia.Headless.XUnit` updated to `12.0.0`; xunit updated from `2.*` to `xunit.v3 3.2.2`
  and `xunit.runner.visualstudio 3.1.5` (Avalonia.Headless.XUnit 12 depends on xunit v3).
- Package version bumped to `2.0.0`.

### Test results

98 tests — 98 passed, 0 failed.

---

## [1.1.0] — 2025 (initial public release)

- Initial release targeting Avalonia 11.x.
