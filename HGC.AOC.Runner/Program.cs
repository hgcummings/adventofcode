using System.Diagnostics;
using System.Text;
using HGC.AOC.Common;
using HGC.AOC.Runner;
using Spectre.Console;

if (!(args.Length == 1 && args[0] == "all"))
{
    var solution = HGC.AOC._2026.Entry.Current();
    if (args.Length > 0)
    {
        var part = args.Length > 1 ? int.Parse(args[1]) : 2;
        solution = HGC.AOC._2026.Entry.DayPart(int.Parse(args[0]), part);
    }

    Console.WriteLine($"= Running {solution.GetType().FullName} =".ExpandEdges(80));
    var stopwatch = new Stopwatch();
    stopwatch.Start();
    var answer = solution.Answer();
    stopwatch.Stop();
    var answerString = answer?.ToString();
    Console.WriteLine($"= Completed in {stopwatch.ElapsedMilliseconds}ms =".ExpandEdges(80));
    Console.WriteLine(answerString);
    if (answerString != null)
    {
        new TextCopy.Clipboard().SetText(answerString);
    }
}
else
{
    var solutions = HGC.AOC._2026.Entry.All();

    var progressReporters = solutions
        .Select(s => new ConsoleProgressReporter($"Day {int.Parse(s.GetType().Namespace!.Split('_').Last())}"))
        .ToList();

    var threads = solutions
        .Select((s, i) => new Thread(() => progressReporters[i].Run(s))).ToList();

    // The progress bars use characters outside the default Windows console encoding
    Console.OutputEncoding = Encoding.UTF8;
    // The cursor is hidden during the live display, so restore it if the run is cancelled
    Console.CancelKeyPress += (_, _) => AnsiConsole.Cursor.Show();

    foreach (var thread in threads)
    {
        thread.Start();
    }

    new ProgressDisplay(progressReporters).RunUntilComplete();

    foreach (var thread in threads)
    {
        thread.Join();
    }
}
