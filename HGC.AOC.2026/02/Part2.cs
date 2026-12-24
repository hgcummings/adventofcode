using HGC.AOC.Common;

namespace HGC.AOC._2026._02;

public class Part2 : ISolution
{
    const string Order = "roygbv";
    const string Rank = "rvbgyo";
    
    public object? Answer(ProgressReporter progress)
    {
        var instructions = this.ReadInput().Trim();
        long distance = 0;
        int current = Order.IndexOf('r');

        var i = 0;
        foreach (var step in instructions.OrderBy(step => Rank.IndexOf(step)))
        {
            var next = Order.IndexOf(step);
            distance += next > current ? next - current : 6 + next - current;
            current = next;
            progress.Report(distance.ToString(), ++i, instructions.Length);
        }

        return distance;
    }
}