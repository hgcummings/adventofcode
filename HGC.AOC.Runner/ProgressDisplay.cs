using Spectre.Console;

namespace HGC.AOC.Runner;

/// <summary>
/// Renders a table with one row per solution, refreshed until every solution has finished.
/// </summary>
public class ProgressDisplay(IReadOnlyList<ConsoleProgressReporter> reporters)
{
    const int RefreshIntervalMs = 100;
    const int BarWidth = 30;
    const int PercentWidth = 4;
    const int TimeWidth = 8;

    readonly int labelWidth = reporters.Max(r => r.Label.Length);

    public void RunUntilComplete()
    {
        if (AnsiConsole.Profile.Capabilities.Ansi && !Console.IsOutputRedirected)
        {
            AnsiConsole.Live(BuildTable()).AutoClear(true).Start(context =>
            {
                while (!IsComplete())
                {
                    Thread.Sleep(RefreshIntervalMs);
                    context.UpdateTarget(BuildTable());
                }
            });
        }
        else
        {
            while (!IsComplete())
            {
                Thread.Sleep(RefreshIntervalMs);
            }
        }

        // The live view is cropped to the height of the terminal, so write the final results out normally
        AnsiConsole.Write(BuildTable());
    }

    bool IsComplete() => reporters.All(r => r.Current.Status != RunStatus.Running);

    Table BuildTable()
    {
        // Each of the five columns has a space of padding either side
        var fixedWidth = labelWidth + BarWidth + PercentWidth + TimeWidth + 5 * 2;
        var textWidth = Math.Max(10, AnsiConsole.Profile.Width - fixedWidth);

        var table = new Table().NoBorder().HideHeaders();
        table.AddColumn(new TableColumn("").Width(labelWidth).NoWrap());
        table.AddColumn(new TableColumn("").Width(BarWidth).NoWrap());
        table.AddColumn(new TableColumn("").Width(PercentWidth).NoWrap().RightAligned());
        table.AddColumn(new TableColumn("").Width(TimeWidth).NoWrap().RightAligned());
        table.AddColumn(new TableColumn("").Width(textWidth));

        foreach (var reporter in reporters)
        {
            var progress = reporter.Current;
            var colour = progress.Status switch
            {
                RunStatus.Completed => Color.Green,
                RunStatus.Failed => Color.Red,
                _ => Color.Yellow
            };
            // Text (unlike Markup) treats its content literally, so there's no need to escape square brackets
            var text = progress.Status == RunStatus.Running
                ? new Text(ToSingleLine(progress.Text, textWidth), new Style(Color.Grey))
                : new Text(progress.Text, new Style(colour));

            table.AddRow(
                new Text(reporter.Label),
                Bar(progress.Fraction, colour),
                new Text($"{Math.Floor(progress.Fraction * 100)}%"),
                new Text(FormatElapsed(reporter.Elapsed), new Style(Color.Blue)),
                text);
        }

        return table;
    }

    static Markup Bar(double fraction, Color colour)
    {
        var filled = (int) (fraction * BarWidth);
        return new Markup(
            $"[{colour.ToMarkup()}]{new string('━', filled)}[/][grey23]{new string('━', BarWidth - filled)}[/]");
    }

    static string ToSingleLine(string text, int maxWidth)
    {
        var line = text.ReplaceLineEndings(" ");
        return line.Length <= maxWidth ? line : line[..(maxWidth - 1)] + "…";
    }

    static string FormatElapsed(TimeSpan elapsed) =>
        elapsed.TotalMinutes >= 1
            ? $"{(int) elapsed.TotalMinutes}m {elapsed.Seconds:00}s"
            : $"{elapsed.TotalSeconds:0.00}s";
}
