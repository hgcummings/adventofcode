using HGC.AOC.Common;

namespace HGC.AOC._2026._01;

public class Part2 : ISolution
{
    public object? Answer(ProgressReporter progress)
    {
        var tally = new Tally<long>();

        var lines = this.ReadInputLines("input.txt").ToList();
        for (var i = 0; i < lines.Count; ++i)
        {
            var value = long.Parse(lines[i]);
            tally.Increment(value);
            progress.Report(i.ToString(), i, lines.Count);
        }
        
        return tally.Ranking.Reverse().Take(3).Product();
    }
}