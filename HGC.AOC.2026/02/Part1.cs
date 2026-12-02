using HGC.AOC.Common;

namespace HGC.AOC._2026._02;

public class Part1 : ISolution
{
    const string Order = "roygbv";
    
    public object? Answer()
    {
        var instructions = this.ReadInput().Trim();
        long distance = 0;
        int current = Order.IndexOf('r');

        foreach (var step in instructions)
        {
            var next = Order.IndexOf(step);
            distance += next > current ? next - current : 6 + next - current;
            current = next;
        }

        return distance;
    }
}