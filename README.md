# dotnet-tui-toolkit

Rich interactive terminal UI framework for .NET - tables, progress, trees, layouts.

> Status: early scaffold. Public API shape is defined; implementations are pending.

## Features

- Composable `IRenderable` widgets: tables, trees, progress bars, panels, grid layouts
- Live regions (`ILiveDisplay`) that redraw in place at a bounded refresh rate
- Styles with 16 / 256 / true-color output and automatic capability detection
- ASCII fallback when Unicode box-drawing is unavailable
- `ITerminal` abstraction so every widget can be rendered and asserted in tests without a TTY
- Zero dependencies beyond the BCL, targets `net8.0`

## Quick start

```csharp
using DotnetTuiToolkit;

var console = TuiConsole.Create(new TuiOptions
{
    ColorMode = ColorMode.Auto,
    UseUnicode = true,
});

console.WriteLine("Deploying...", new Style(ConsoleColor.Cyan, Decoration: Decoration.Bold));

await using var live = await console.LiveAsync(new ProgressBar(total: 100));
for (var i = 0; i <= 100; i += 10)
{
    live.Update(new ProgressBar(total: 100, value: i));
    await Task.Delay(50);
}
```

Rendering to a string for tests or logs:

```csharp
var text = console.RenderToString(table, width: 80);
```

## Installation

```bash
dotnet add package dotnet-tui-toolkit
```

Or from source:

```bash
git clone <repo-url>
cd dotnet-tui-toolkit
dotnet build
```

## License

MIT - see [LICENSE](LICENSE).
