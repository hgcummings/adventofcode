using HGC.AOC.Common;

namespace HGC.AOC._2026._01;

public class Part2 : ISolution
{
    public object? Answer()
    {
        var tally = new Tally<long>();

        var lines = this.ReadInputLines().ToList();
        foreach (var line in lines)
        {
            tally.Increment(Int64.Parse(line));
        }
        
        return tally.Ranking.Reverse().Take(3).Product();
    }
}