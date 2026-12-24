using System.Diagnostics;
using HGC.AOC.Common;

namespace HGC.AOC.Runner;

public enum RunStatus
{
    Running,
    Completed,
    Failed
}

public record ProgressSnapshot(RunStatus Status, string Text, double Fraction);

/// <summary>
/// Runs a single solution and records its latest progress. Reporting only stores the values, so that solutions can
/// report from tight loops; <see cref="ProgressDisplay"/> reads them from another thread at its own pace.
/// </summary>
public class ConsoleProgressReporter(string label) : ProgressReporter
{
    readonly Stopwatch stopwatch = new();
    volatile ProgressSnapshot current = new(RunStatus.Running, "", 0);

    public string Label { get; } = label;
    public ProgressSnapshot Current => current;
    public TimeSpan Elapsed => stopwatch.Elapsed;

    public override void Report(string description, int amount, int target)
    {
        var fraction = target > 0 ? Math.Clamp((double) amount / target, 0, 1) : 0;
        current = new ProgressSnapshot(RunStatus.Running, description, fraction);
    }

    public void Run(ISolution solution)
    {
        stopwatch.Start();
        try
        {
            var answer = solution.Answer(this)?.ToString() ?? "(no answer)";
            stopwatch.Stop();
            current = new ProgressSnapshot(RunStatus.Completed, answer, 1);
        }
        catch (Exception e)
        {
            stopwatch.Stop();
            current = current with { Status = RunStatus.Failed, Text = $"{e.GetType().Name}: {e.Message}" };
        }
    }
}
