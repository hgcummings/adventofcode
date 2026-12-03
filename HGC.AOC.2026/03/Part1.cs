using HGC.AOC.Common;

namespace HGC.AOC._2026._03;

public class Part1 : ISolution
{
    static readonly List<string> Map = [];

    public object? Answer()
    {
        foreach (var line in this.ReadInputLines())
        {
            Map.Add(line);
        }
        
        int height = Map.Count;
        int width = Map[0].Length;

        long squares = 0;

        for (var x1 = 0; x1 < width - 1; ++x1)
        {
            for (var y1 = 0; y1 < height - 1; ++y1)
            {
                for (var size = 1; x1 + size < width && y1 + size < height; ++size)
                {
                    var x2 = x1 + size;
                    var y2 = y1 + size;
                    if (Map[y1][x1] == '#' && Map[y2][x1] == '#' &&
                        Map[y1][x2] == '#' && Map[y2][x2] == '#')
                    {
                        squares++;
                    }
                }
            }
        }
        
        return squares;
    }
}