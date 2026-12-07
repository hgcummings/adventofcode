using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices.JavaScript;
using System.Text.RegularExpressions;
using HGC.AOC.Common;

namespace HGC.AOC._2026._07;

public class Part1 : ISolution
{
    static Regex AtRegex = new Regex("(?'Key'[A-Z]+) is at (?'X'[0-9]+),(?'Y'[0-9]+)");
    static Regex RelativeRegex = new Regex("(?'Key'[A-Z]+) is (?'X'[+-][0-9]+),(?'Y'[+-][0-9]+) from (?'FromKey'[A-Z]+)");
    static Regex BetweenRegex = new Regex("(?'Key'[A-Z]+) is between (?'FromKey'[A-Z]+) and (?'ToKey'[A-Z]+)");
    
    public object? Answer()
    {
        var resolved = new Dictionary<string, Point>();
        var relative = new List<RelativeData>();
        var between = new List<BetweenData>();
        
        foreach (var line in this.ReadInputLines())
        {
            var atMatch = AtRegex.Match(line);
            if (atMatch.Success)
            {
                var atData = atMatch.Parse<AtData>();
                resolved.Add(atData.Key, new Point(atData.X, atData.Y));
                continue;
            }

            var relMatch = RelativeRegex.Match(line);
            if (relMatch.Success)
            {
                var relData = relMatch.Parse<RelativeData>();
                relative.Add(relData);
                continue;
            }

            var betMatch = BetweenRegex.Match(line);
            if (betMatch.Success)
            {
                var betData = betMatch.Parse<BetweenData>();
                between.Add(betData);
                continue;
            }

            throw new InvalidOperationException("Unrecognised instruction " + line);
        }

        while (!resolved.ContainsKey("SHOVEL"))
        {
            foreach (var entry in relative.ToList())
            {
                if (resolved.ContainsKey(entry.Key))
                {
                    relative.Remove(entry);
                    continue;
                }
                
                if (resolved.ContainsKey(entry.FromKey))
                {
                    var from = resolved[entry.FromKey];
                    resolved.Add(entry.Key,
                        new Point(from.X + entry.X, from.Y + entry.Y));
                    relative.Remove(entry);
                }
            }

            foreach (var entry in between.ToList())
            {
                if (resolved.ContainsKey(entry.Key))
                {
                    between.Remove(entry);
                    continue;
                }
                
                if (resolved.ContainsKey(entry.FromKey) &&
                    resolved.ContainsKey(entry.ToKey))
                {
                    var from = resolved[entry.FromKey];
                    var to = resolved[entry.ToKey];
                    resolved.Add(entry.Key,
                        new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2));
                    between.Remove(entry);
                }
            }
        }

        return $"{resolved["SHOVEL"].X},{resolved["SHOVEL"].Y}";
    }
    
    private class AtData
    {
        public string Key { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
    }

    private class RelativeData
    {
        public string Key { get; set; }
        public string FromKey { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
    }

    private class BetweenData
    {
        public string Key { get; set; }
        public string FromKey { get; set; }
        public string ToKey { get; set; }
    }
}