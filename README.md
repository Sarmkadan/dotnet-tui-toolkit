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
