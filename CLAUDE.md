# dotnet-tui-toolkit

Rich interactive terminal UI framework for .NET (net8.0). Zero external dependencies.

## Commands

```bash
dotnet build                      # build everything (warnings are errors)
dotnet test                       # run xunit tests
dotnet pack src/dotnet-tui-toolkit -c Release   # produce NuGet package
```

## Layout

- `src/dotnet-tui-toolkit/` - library, assembly and root namespace `DotnetTuiToolkit`
- `tests/dotnet-tui-toolkit.Tests/` - xunit tests, namespace `DotnetTuiToolkit.Tests`
- `Directory.Build.props` - shared compiler settings (nullable, latest C#, warnings as errors)

## Architecture

- `IRenderable` - every widget. `Measure(maxWidth)` then `Render(width)` into `Segment`s.
- `Segment` / `Style` - atomic styled text run; `Style.Combine` merges overlays.
- `ITerminal` - the only place that touches `System.Console`. Widgets never write directly.
- `TuiConsole` - entry point; owns an `ITerminal` and `TuiOptions`, renders one-shot or via `ILiveDisplay`.
- `ILiveDisplay` - in-place redraw region throttled by `TuiOptions.RefreshRate`.

Rendering is pull-based and pure: widgets produce segments, the console decides how to emit them
(ANSI, plain, or into a string for tests).

## Conventions

- File-scoped namespaces, 4-space indent, braces always (see `.editorconfig`).
- XML doc comments on every public member; `GenerateDocumentationFile` is on, missing docs fail the build.
- Public types are `sealed` unless designed for inheritance.
- Widgets are immutable records or classes with init-only properties; updates create new instances.
- Tests render through a fake `ITerminal` or `TuiConsole.RenderToString`; never require a real TTY.
- No `Console.*` calls outside the `ITerminal` implementation.
