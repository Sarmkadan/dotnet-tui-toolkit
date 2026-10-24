# dotnet-tui-toolkit

Rich interactive terminal UI framework for .NET - tables, progress, trees, layouts.

> Status: early scaffold. Public API shape is defined; implementations are pending.

## Features

- Composable `IRenderable` widgets: tables, trees, progress bars, panels, grid layouts
- Live regions (`ILiveDisplay`) that redraw in place at a bounded refresh rate
- Styles with 16 / 256 / true-color output and automatic capability detection
- ASCII fallback when Unicode box-drawing is unavailable
- `ITerminal` abstraction so every widget can be rendered and asserted in tests without a TTY
- No third-party dependencies (Microsoft.Extensions.* only), targets `net8.0`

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
using DotnetTuiToolkit;

var console = TuiConsole.Create();

var table = new Table()
    .AddColumn("Service")
    .AddColumn("Status")
    .AddRow("api", "running");

var text = console.RenderToString(table, width: 80);
```

## Widgets

Every widget implements `IRenderable`. Pass one to `console.Write` to print it, or to `console.RenderToString` to get the text back.
The output blocks show what each snippet prints at width 40 without color.

### Table

```csharp
using DotnetTuiToolkit;

var console = TuiConsole.Create(new TuiOptions { UseUnicode = false, FixedWidth = 40 });

var table = new Table { Title = "Services", UseUnicode = false }
    .AddColumn(new TableColumn("Name"))
    .AddColumn(new TableColumn("Status", Justify.Center))
    .AddColumn(new TableColumn("Port", Justify.Right))
    .AddRow("api", "running", "8080")
    .AddRow("worker", "stopped", "-")
    .AddRow("db", "running", "5432");

console.Write(table);
```

Output:

```text
+------- Services -+------+
| Name   | Status  | Port |
+--------+---------+------+
| api    | running | 8080 |
| worker | stopped |    - |
| db     | running | 5432 |
+--------+---------+------+
```

Use `Table` for records with several fields that readers compare across rows.

### Tree

```csharp
using DotnetTuiToolkit;

var console = TuiConsole.Create(new TuiOptions { UseUnicode = false, FixedWidth = 40 });

var src = new TreeNode("src")
    .AddChild("Program.cs")
    .AddChild(new TreeNode("Widgets").AddChild("Table.cs").AddChild("Tree.cs"));
var root = new TreeNode("my-app").AddChild(src).AddChild("README.md");

var tree = new Tree(root) { UseUnicode = false };
console.Write(tree);
```

Output:

```text
my-app
|-- src
|   |-- Program.cs
|   `-- Widgets
|       |-- Table.cs
|       `-- Tree.cs
`-- README.md
```

Use `Tree` for hierarchies such as directory listings, dependency graphs, or nested configuration.

### Panel

```csharp
using DotnetTuiToolkit;

var console = TuiConsole.Create(new TuiOptions { UseUnicode = false, FixedWidth = 40 });

var panel = new Panel(new Text("Build succeeded.\n0 errors, 3 warnings."))
{
    Title = "Result",
    Border = BoxBorder.Ascii,
    Padding = 2,
};

console.Write(panel);
```

Output:

```text
+ Result ------------------------------+
|  Build succeeded.                    |
|  0 errors, 3 warnings.               |
+--------------------------------------+
```

Use `Panel` to frame a block of output, such as a summary or an error, so it stands apart from the surrounding text.

### Columns

```csharp
using DotnetTuiToolkit;

var console = TuiConsole.Create(new TuiOptions { UseUnicode = false, FixedWidth = 40 });

var cpu = new Panel(new Text("42%")) { Title = "CPU", Border = BoxBorder.Ascii };
var memory = new Panel(new Text("3.1 GB used")) { Title = "Memory", Border = BoxBorder.Ascii };

var columns = new Columns(cpu, memory) { Gap = 2, Ratios = [1, 2] };
console.Write(columns);
```

Output:

```text
+ CPU -----+  + Memory ----------------+
| 42%      |  | 3.1 GB used            |
+----------+  +------------------------+
```

Use `Columns` to place several widgets side by side, such as a row of metric panels.

### Rule

```csharp
using DotnetTuiToolkit;

var console = TuiConsole.Create(new TuiOptions { UseUnicode = false, FixedWidth = 40 });

var rule = new Rule("Summary") { UseUnicode = false, Alignment = Justify.Left };

console.Write(rule);
```

Output:

```text
-- Summary -----------------------------
```

Use `Rule` to separate sections of a report with a labelled horizontal line.

### Text

```csharp
using DotnetTuiToolkit;

var console = TuiConsole.Create(new TuiOptions { UseUnicode = false, FixedWidth = 40 });

var status = new Text(
    "Deployed 12 services in 3.2 s.",
    new Style(ConsoleColor.Green, Decoration: Decoration.Bold))
{
    Alignment = Justify.Center,
};

console.Write(status);
```

Output:

```text
     Deployed 12 services in 3.2 s.
```

Use `Text` for a single styled or aligned line, such as a status message under a heading.

### Padder

```csharp
using DotnetTuiToolkit;

var console = TuiConsole.Create(new TuiOptions { UseUnicode = false, FixedWidth = 40 });

var text = new Text("Indented by two columns.");
var padded = new Padder(text, Padding.Symmetric(horizontal: 2, vertical: 1));

console.Write(padded);
```

Output:

```text

  Indented by two columns.
```

Use `Padder` to inset a widget from its surroundings, for example to indent a block under a heading.

### Planned

- `Grid` - rows and columns with explicit cell placement; `Columns` currently only lays children out side by side
- `Layout` - named regions split vertically or horizontally, for full-screen dashboards

## Configuration

`TuiOptions` is passed to `TuiConsole.Create` (or to the `TuiConsole` constructor). Every property has a default, so `new TuiOptions()` is a valid starting point.

| Property | Type | Default | Meaning |
|----------|------|---------|---------|
| `ColorMode` | `ColorMode` | `ColorMode.Auto` | How color escape sequences are emitted. See the list below. |
| `UseUnicode` | `bool` | `true` | Allows Unicode box-drawing and symbol characters. `false` uses ASCII fallbacks everywhere. |
| `RefreshRate` | `TimeSpan` | 100 ms | Maximum redraw frequency for live regions. Must be greater than zero. |
| `FixedWidth` | `int?` | `null` | Width in columns to render at, overriding the terminal width. Must be greater than zero when set. |
| `DefaultStyle` | `Style` | `Style.Plain` | Base style merged beneath every segment that is written. |
| `HideCursorDuringLive` | `bool` | `true` | Hides the cursor while a live display is active. |

`ColorMode` values:

- `Auto` - pick `Standard` or `None` from the terminal's ANSI support (see below). This is the default.
- `None` - never emit color escape sequences.
- `Standard` - the 16 standard ANSI colors.
- `EightBit` - the 256-color palette.
- `TrueColor` - 24-bit color.

`Auto` is resolved once, when `TuiConsole.Create` runs: it becomes `Standard` if the terminal reports `SupportsAnsi`, and `None` otherwise. The resolved value is visible afterwards as `console.Options.ColorMode`. The `TuiConsole` constructor does not resolve `Auto`, and `RenderToString` renders it the same way as `Standard`, so use `Create` for real output.

For a CI-friendly setup, where logs are plain text and the width should not depend on the runner, turn off color and Unicode and fix the width:

```csharp
using DotnetTuiToolkit;

var console = TuiConsole.Create(new TuiOptions
{
    ColorMode = ColorMode.None,
    UseUnicode = false,
    FixedWidth = 100,
});
```

## Testing your own widgets

A widget is any class that implements `IRenderable`. `Measure(maxWidth)` reports the width range the widget would like, and `Render(width)` yields the segments that make it up, with `Segment.LineBreak` between lines. A widget returns segments and never writes to the console itself: the project rule (see `CLAUDE.md`) is that widgets never call `System.Console`, and only the `ITerminal` implementation does. That is what lets tests render a widget without a TTY.

The following widget draws a three-line box around a greeting:

```csharp
using DotnetTuiToolkit;

public sealed class HelloBox : IRenderable
{
    private readonly string _greeting;

    public HelloBox(string name)
    {
        _greeting = $"Hello, {name}!";
    }

    private int PreferredWidth => _greeting.Length + 4;

    public Measurement Measure(int maxWidth) => new(Min: 5, Preferred: PreferredWidth);

    public IEnumerable<Segment> Render(int width)
    {
        var boxWidth = Math.Min(width, PreferredWidth);
        var inner = Math.Max(0, boxWidth - 4);
        var text = _greeting.Length > inner ? _greeting[..inner] : _greeting.PadRight(inner);
        var border = "+" + new string('-', inner + 2) + "+";

        yield return new Segment(border);
        yield return Segment.LineBreak;
        yield return new Segment($"| {text} |");
        yield return Segment.LineBreak;
        yield return new Segment(border);
    }
}
```

`Render` must not produce lines wider than `width`, so the example clips the greeting when the parent offers fewer columns. It assumes the parent gives at least `Min` columns.

To assert the output, render the widget through a `TuiConsole` that wraps a fake `ITerminal`. The toolkit's test project includes `tests/dotnet-tui-toolkit.Tests/FakeTerminal.cs`, an in-memory `ITerminal` that records every written segment in `Written` and `Output`, and that can simulate resizes. It is not part of the NuGet package, so copy it into your own test project. The first test uses `RenderToString`, and the second uses `Write` and then inspects `terminal.Output`:

```csharp
using DotnetTuiToolkit;
using DotnetTuiToolkit.Tests;
using Xunit;

public sealed class HelloBoxTests
{
    [Fact]
    public void RendersBoxAroundGreeting()
    {
        var console = new TuiConsole(new FakeTerminal(width: 20), new TuiOptions { ColorMode = ColorMode.None });

        var output = console.RenderToString(new HelloBox("world"), width: 20);

        var expected = string.Join(Environment.NewLine,
            "+---------------+",
            "| Hello, world! |",
            "+---------------+");
        Assert.Equal(expected, output);
    }

    [Fact]
    public void Write_SendsSegmentsToFakeTerminal()
    {
        var terminal = new FakeTerminal(width: 20);
        var console = new TuiConsole(terminal, new TuiOptions { ColorMode = ColorMode.None, FixedWidth = 20 });

        console.Write(new HelloBox("world"));

        Assert.Equal("+---------------+\n| Hello, world! |\n+---------------+\n", terminal.Output);
    }
}
```

`RenderToString` joins lines with `Environment.NewLine`, while `Write` emits `\n` line breaks into the fake terminal, so the expected strings differ by that detail. Pass `ColorMode.None` in tests unless the test is about color; that keeps assertions free of escape sequences.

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
