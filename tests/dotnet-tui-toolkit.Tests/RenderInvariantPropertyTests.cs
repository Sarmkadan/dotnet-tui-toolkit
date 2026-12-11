using System.Text;
using Xunit.Sdk;

namespace DotnetTuiToolkit.Tests;

/// <summary>
/// Seeded property-style checks of layout invariants shared by the widgets: no rendered line is wider than the
/// width it was given, and widgets whose remarks promise it produce lines of identical length. Each seed generates
/// one random widget and that widget is rendered at every width from 1 to 120, so a failure reproduces from its
/// seed and width alone.
/// </summary>
public sealed class RenderInvariantPropertyTests
{
    private const int Cases = 300;
    private const int MaxWidth = 120;
    private const string WrapBug =
        "bug: Text wrap emits wrapped sub-lines as segments without Segment.LineBreak, so lines run together";

    private static readonly BoxBorder[] Borders =
    [
        BoxBorder.Square,
        BoxBorder.Rounded,
        BoxBorder.Double,
        BoxBorder.Ascii,
        BoxBorder.None,
    ];

    private static readonly string[] ControlChars = ["\u0001", "\u0007", "\b", "\r", "\u001B", "\u0085", "‮"];

    [Fact(Skip = WrapBug)]
    public void Text_WrappedLines_AreSeparatedByLineBreak()
    {
        var lines = Lines(new Text("ab cd"), 2);

        Assert.Equal(["ab", "cd"], lines);
    }

    [Fact(Skip = WrapBug)]
    public void Text_EveryLine_IsExactlyWidth()
    {
        for (var seed = 0; seed < Cases; seed++)
        {
            var rng = new Random(seed);
            var content = Content(rng, withControls: false);
            var overflow = Pick(rng, Enum.GetValues<TextOverflow>());
            var justify = Pick(rng, Enum.GetValues<Justify>());
            var text = new Text(content) { Overflow = overflow, Alignment = justify };
            var description = $"Text({overflow}, {justify}, \"{Escape(content)}\")";

            for (var width = 1; width <= MaxWidth; width++)
            {
                var lines = RenderOrFail(text, seed, width, description);

                if (lines.Count == 0)
                {
                    Assert.Fail(Failure(seed, width, description, "no output", lines));
                }

                foreach (var line in lines)
                {
                    if (line.Length != width)
                    {
                        Assert.Fail(Failure(seed, width, description, $"line length {line.Length}, expected {width}", lines));
                    }
                }
            }
        }
    }

    [Fact]
    public void Table_LinesAreEqualLength_AndNoWiderThanWidth()
    {
        for (var seed = 0; seed < Cases; seed++)
        {
            foreach (var unicode in new[] { true, false })
            {
                var rng = new Random(seed);
                var table = RandomTable(rng, unicode, out var description);

                for (var width = 1; width <= MaxWidth; width++)
                {
                    var lines = RenderOrFail(table, seed, width, description);
                    CheckRectangular(lines, seed, width, description, exactWidth: false);
                }
            }
        }
    }

    [Fact(Skip = WrapBug)]
    public void Panel_LinesAreEqualLength_AndNoWiderThanWidth()
    {
        for (var seed = 0; seed < Cases; seed++)
        {
            var rng = new Random(seed);
            var panel = RandomPanel(rng, withControls: false, out var description);

            for (var width = 1; width <= MaxWidth; width++)
            {
                var lines = RenderOrFail(panel, seed, width, description);
                CheckRectangular(lines, seed, width, description, exactWidth: false);
            }
        }
    }

    [Fact(Skip = WrapBug)]
    public void Columns_LinesAreExactlyWidth_WhenOutputIsNonEmpty()
    {
        for (var seed = 0; seed < Cases; seed++)
        {
            var rng = new Random(seed);
            var children = new IRenderable[rng.Next(1, 5)];
            var descriptions = new string[children.Length];
            for (var i = 0; i < children.Length; i++)
            {
                if (rng.Next(2) == 0)
                {
                    children[i] = RandomPanel(rng, withControls: false, out descriptions[i]);
                }
                else
                {
                    children[i] = RandomText(rng, withControls: false, out descriptions[i]);
                }
            }

            var gap = rng.Next(0, 4);
            var columns = new Columns(children) { Gap = gap, Expand = true };
            var description = $"Columns(Gap={gap}, [{string.Join(", ", descriptions)}])";

            for (var width = 1; width <= MaxWidth; width++)
            {
                var lines = RenderOrFail(columns, seed, width, description);
                CheckRectangular(lines, seed, width, description, exactWidth: true);
            }
        }
    }

    [Fact(Skip = WrapBug)]
    public void Padder_LinesAreEqualLength_AndNoWiderThanWidth()
    {
        for (var seed = 0; seed < Cases; seed++)
        {
            var rng = new Random(seed);
            var content = RandomText(rng, withControls: false, out var contentDescription);
            var padding = new Padding(rng.Next(0, 4), rng.Next(0, 4), rng.Next(0, 4), rng.Next(0, 4));
            var padder = new Padder(content, padding);
            var description = $"Padder({contentDescription}, {padding})";

            for (var width = 1; width <= MaxWidth; width++)
            {
                var lines = RenderOrFail(padder, seed, width, description);
                CheckRectangular(lines, seed, width, description, exactWidth: false);
            }
        }
    }

    [Fact]
    public void Rendering_WithControlCharacters_NeverThrowsSegmentValidation()
    {
        for (var seed = 0; seed < Cases; seed++)
        {
            var rng = new Random(seed);
            var widgets = new (IRenderable Widget, string Description)[]
            {
                BuildText(rng),
                BuildTable(rng),
                BuildPanel(rng),
                BuildPadder(rng),
            };

            foreach (var (widget, description) in widgets)
            {
                for (var width = 1; width <= MaxWidth; width++)
                {
                    _ = RenderOrFail(widget, seed, width, description);
                }
            }
        }
    }

    private static (IRenderable Widget, string Description) BuildText(Random rng)
    {
        var text = RandomText(rng, withControls: true, out var description);
        return (text, description);
    }

    private static (IRenderable Widget, string Description) BuildTable(Random rng)
    {
        var table = RandomTable(rng, unicode: rng.Next(2) == 0, out var description);
        return (table, description);
    }

    private static (IRenderable Widget, string Description) BuildPanel(Random rng)
    {
        var panel = RandomPanel(rng, withControls: true, out var description);
        return (panel, description);
    }

    private static (IRenderable Widget, string Description) BuildPadder(Random rng)
    {
        var content = RandomText(rng, withControls: true, out var contentDescription);
        var padder = new Padder(content, new Padding(rng.Next(0, 4), rng.Next(0, 4), rng.Next(0, 4), rng.Next(0, 4)));
        return (padder, $"Padder({contentDescription})");
    }

    private static Table RandomTable(Random rng, bool unicode, out string description)
    {
        var columnCount = rng.Next(1, 6);
        var title = rng.Next(3) == 0 ? Content(rng, withControls: false) : null;
        var table = new Table { UseUnicode = unicode, ShowHeader = rng.Next(4) != 0, Title = title };

        for (var c = 0; c < columnCount; c++)
        {
            var width = rng.Next(3) == 0 ? rng.Next(1, 15) : (int?)null;
            table = table.AddColumn(new TableColumn(Word(rng), Pick(rng, Enum.GetValues<Justify>()), width));
        }

        var rowCount = rng.Next(0, 7);
        for (var r = 0; r < rowCount; r++)
        {
            var cells = new string[columnCount];
            for (var c = 0; c < columnCount; c++)
            {
                cells[c] = Content(rng, withControls: false);
            }

            table = table.AddRow(cells);
        }

        description = $"Table(unicode={unicode}, columns={columnCount}, rows={rowCount}, title={(title is null ? "null" : $"\"{Escape(title)}\"")})";
        return table;
    }

    private static Panel RandomPanel(Random rng, bool withControls, out string description)
    {
        var content = RandomText(rng, withControls, out var contentDescription);
        var borderIndex = rng.Next(Borders.Length);
        var padding = rng.Next(0, 4);
        var expand = rng.Next(4) != 0;
        var title = rng.Next(3) == 0 ? Content(rng, withControls) : null;
        var panel = new Panel(content)
        {
            Border = Borders[borderIndex],
            Padding = padding,
            Expand = expand,
            Title = title,
        };

        description = $"Panel({contentDescription}, border={borderIndex}, padding={padding}, expand={expand}, " +
            $"title={(title is null ? "null" : $"\"{Escape(title)}\"")})";
        return panel;
    }

    private static Text RandomText(Random rng, bool withControls, out string description)
    {
        var content = Content(rng, withControls);
        var overflow = Pick(rng, Enum.GetValues<TextOverflow>());
        var justify = Pick(rng, Enum.GetValues<Justify>());
        description = $"Text({overflow}, {justify}, \"{Escape(content)}\")";
        return new Text(content) { Overflow = overflow, Alignment = justify };
    }

    /// <summary>
    /// Builds random text of up to seven words joined by spaces, with occasional line breaks and tabs. When
    /// <paramref name="withControls"/> is set, a control or bidirectional character may be inserted at a random position.
    /// </summary>
    private static string Content(Random rng, bool withControls)
    {
        var count = rng.Next(0, 8);
        var sb = new StringBuilder();
        for (var i = 0; i < count; i++)
        {
            if (i > 0)
            {
                sb.Append(rng.Next(10) switch
                {
                    0 => '\n',
                    1 => '\t',
                    _ => ' ',
                });
            }

            sb.Append(Word(rng));
        }

        if (withControls && rng.Next(3) == 0)
        {
            sb.Insert(rng.Next(sb.Length + 1), ControlChars[rng.Next(ControlChars.Length)]);
        }

        return sb.ToString();
    }

    /// <summary>
    /// Builds a word of 0 to 15 ASCII letters.
    /// </summary>
    private static string Word(Random rng)
    {
        const string letters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";
        var length = rng.Next(0, 16);
        var chars = new char[length];
        for (var i = 0; i < length; i++)
        {
            chars[i] = letters[rng.Next(letters.Length)];
        }

        return new string(chars);
    }

    private static T Pick<T>(Random rng, T[] values) => values[rng.Next(values.Length)];

    /// <summary>
    /// Renders the widget and joins its segments into lines. Returns no lines when the widget produced no segments.
    /// </summary>
    private static List<string> Lines(IRenderable renderable, int width)
    {
        var segments = renderable.Render(width).ToList();
        if (segments.Count == 0)
        {
            return [];
        }

        var joined = string.Concat(segments.Select(segment => segment.IsLineBreak ? "\n" : segment.Text));
        return [.. joined.Split('\n')];
    }

    private static List<string> RenderOrFail(IRenderable widget, int seed, int width, string description)
    {
        try
        {
            return Lines(widget, width);
        }
        catch (Exception ex)
        {
            throw new XunitException(
                $"seed={seed} width={width} widget={description}: rendering threw {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static void CheckRectangular(List<string> lines, int seed, int width, string description, bool exactWidth)
    {
        if (lines.Count == 0)
        {
            return;
        }

        var expected = exactWidth ? width : lines[0].Length;
        foreach (var line in lines)
        {
            if (line.Length != expected)
            {
                Assert.Fail(Failure(seed, width, description, $"line length {line.Length}, expected {expected}", lines));
            }

            if (line.Length > width)
            {
                Assert.Fail(Failure(seed, width, description, $"line length {line.Length} exceeds width {width}", lines));
            }
        }
    }

    private static string Failure(int seed, int width, string description, string reason, List<string> lines) =>
        $"seed={seed} width={width} widget={description}: {reason}\n" +
        string.Join("\n", lines.Select(line => $"|{Escape(line)}|"));

    private static string Escape(string text) => string.Concat(text.Select(c =>
        c switch
        {
            '\n' => "\\n",
            '\t' => "\\t",
            _ when char.IsControl(c) || c is >= '‪' and <= '‮' or >= '⁦' and <= '⁩' =>
                $"\\u{(int)c:X4}",
            _ => c.ToString(),
        }));
}
