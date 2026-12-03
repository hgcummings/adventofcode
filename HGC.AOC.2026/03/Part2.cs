using HGC.AOC.Common;

namespace HGC.AOC._2026._03;

public class Part2 : ISolution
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
                for (var size = 1; size < width - 1 || size < height - 1; ++size)
                {
                    for (var rotation = 0; rotation < size; ++rotation)
                    {
                        var x2 = x1 + size - rotation;
                        var y2 = y1 + rotation;

                        var x3 = x2 - rotation;
                        var y3 = y2 + size - rotation;

                        var x4 = x3 - size + rotation;
                        var y4 = y3 - rotation;
                        
                        if (x2 >= 0 && x2 < width && 
                            x3 >= 0 && x3 < width && 
                            x4 >= 0 && x4 < width &&
                            y2 >= 0 && y2 < height && 
                            y3 >= 0 && y3 < height && 
                            y4 >= 0 && y4 < height &&
                            Map[y1][x1] == '#' && Map[y2][x2] == '#' &&
                            Map[y3][x3] == '#' && Map[y4][x4] == '#')
                        {
                            squares++;
                        }
                    }
                    
                }
            }
        }
        
        return squares;
    }
}