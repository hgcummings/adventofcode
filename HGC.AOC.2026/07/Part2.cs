using System.Drawing;
using MathNet.Numerics.LinearAlgebra;
using System.Text.RegularExpressions;
using HGC.AOC.Common;

namespace HGC.AOC._2026._07;

public class Part2 : ISolution
{
    static Regex AtRegex = new Regex("(?'Key'[A-Z]+) is at (?'X'[0-9]+),(?'Y'[0-9]+)");
    static Regex RelativeRegex = new Regex("(?'Key'[A-Z]+) is (?'X'[+-][0-9]+),(?'Y'[+-][0-9]+) from (?'FromKey'[A-Z]+)");
    static Regex BetweenRegex = new Regex("(?'Key'[A-Z]+) is between (?'FromKey'[A-Z]+) and (?'ToKey'[A-Z]+)");
    
    public object? Answer(ProgressReporter progress)
    {
        var known = new Dictionary<string, Point>();
        var variables = new HashSet<string>();
        var relative = new List<RelativeData>();
        var between = new List<BetweenData>();
        
        foreach (var line in this.ReadInputLines())
        {
            var atMatch = AtRegex.Match(line);
            if (atMatch.Success)
            {
                var atData = atMatch.Parse<AtData>();
                known.Add(atData.Key, new Point(atData.X, atData.Y));
                continue;
            }

            var relMatch = RelativeRegex.Match(line);
            if (relMatch.Success)
            {
                var relData = relMatch.Parse<RelativeData>();
                relative.Add(relData);
                variables.Add(relData.FromKey);
                variables.Add(relData.Key);
                continue;
            }

            var betMatch = BetweenRegex.Match(line);
            if (betMatch.Success)
            {
                var betData = betMatch.Parse<BetweenData>();
                between.Add(betData);
                variables.Add(betData.FromKey);
                variables.Add(betData.Key);
                variables.Add(betData.ToKey);
                continue;
            }

            throw new InvalidOperationException("Unrecognised instruction " + line);
        }

        bool resolvedNew;
        do
        {
            resolvedNew = false;
            foreach (var entry in relative.ToList())
            {
                if (known.ContainsKey(entry.Key) && known.ContainsKey(entry.FromKey))
                {
                    relative.Remove(entry);
                    continue;
                }

                if (known.ContainsKey(entry.FromKey))
                {
                    var from = known[entry.FromKey];
                    known.Add(entry.Key,
                        new Point(from.X + entry.X, from.Y + entry.Y));
                    resolvedNew = true;
                    relative.Remove(entry);
                }
                else if (known.ContainsKey(entry.Key))
                {
                    var to = known[entry.Key];
                    known.Add(entry.FromKey,
                        new Point(to.X - entry.X, to.Y - entry.Y));
                    resolvedNew = true;
                    relative.Remove(entry);
                }
            }

            foreach (var entry in between.ToList())
            {
                if (known.ContainsKey(entry.Key) &&
                    known.ContainsKey(entry.FromKey) &&
                    known.ContainsKey(entry.ToKey))
                {
                    between.Remove(entry);
                    continue;
                }

                if (known.ContainsKey(entry.FromKey) &&
                    known.ContainsKey(entry.ToKey))
                {
                    var from = known[entry.FromKey];
                    var to = known[entry.ToKey];
                    known.Add(entry.Key,
                        new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2));
                    resolvedNew = true;
                    between.Remove(entry);
                }
                else if (known.ContainsKey(entry.FromKey) &&
                         known.ContainsKey(entry.Key))
                {
                    var from = known[entry.FromKey];
                    var mid = known[entry.Key];
                    known.Add(entry.ToKey,
                        new Point(
                            from.X + (mid.X - from.X) * 2,
                            from.Y + (mid.Y - from.Y) * 2));
                    resolvedNew = true;
                    between.Remove(entry);
                }
                else if (known.ContainsKey(entry.Key) &&
                         known.ContainsKey(entry.ToKey))
                {
                    var mid = known[entry.Key];
                    var to = known[entry.ToKey];
                    known.Add(entry.FromKey,
                        new Point(
                            to.X - (to.X - mid.X) * 2,
                            to.Y - (to.Y - mid.Y) * 2));
                    resolvedNew = true;
                    between.Remove(entry);
                }
            }
            
            progress.Report(known.Count.ToString(), known.Count, variables.Count);
        } while (resolvedNew);

        var unknowns = variables.Where(v => !known.ContainsKey(v)).ToList();

        int n = unknowns.Count;
        var A = Matrix<double>.Build.Dense(between.Count + relative.Count, n);
        var B = Matrix<double>.Build.Dense(between.Count + relative.Count, 2);
        
        for (var i = 0; i < between.Count; ++i)
        {
            var eq = between[i];
            var u = eq.Key;
            var v = eq.FromKey;
            var w = eq.ToKey;
            if (!known.ContainsKey(u) && !known.ContainsKey(v) && !known.ContainsKey(w))
            {
                A[i, unknowns.IndexOf(u)] = 2;
                A[i, unknowns.IndexOf(v)] = -1;
                A[i, unknowns.IndexOf(w)] = -1;
                B[i, 0] = 0;
                B[i, 1] = 0;
            }
            else if (known.ContainsKey(u))
            {
                A[i, unknowns.IndexOf(v)] = 1;
                A[i, unknowns.IndexOf(w)] = 1;
                B[i, 0] = 2 * known[u].X;
                B[i, 1] = 2 * known[u].Y;
            }
            else if (known.ContainsKey(v))
            {
                A[i, unknowns.IndexOf(u)] = 2;
                A[i, unknowns.IndexOf(w)] = -1;
                B[i, 0] = known[v].X;
                B[i, 1] = known[v].Y;
            }
            else if (known.ContainsKey(w))
            {
                A[i, unknowns.IndexOf(u)] = 2;
                A[i, unknowns.IndexOf(v)] = -1;
                B[i, 0] = known[w].X;
                B[i, 1] = known[w].Y;
            }
        }
        
        for (var i = 0; i < relative.Count; ++i)
        {
            A[i + between.Count, unknowns.IndexOf(relative[i].Key)] = 1;
            A[i + between.Count, unknowns.IndexOf(relative[i].FromKey)] = -1;
            B[i + between.Count, 0] = relative[i].X;
            B[i + between.Count, 1] = relative[i].Y;
        }

        var svd  = A.Svd();
        var sln = svd.Solve(B);

        return $"{Math.Round(sln[unknowns.IndexOf("X"), 0])}," +
               $"{Math.Round(sln[unknowns.IndexOf("X"), 1])}";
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