using System.Collections.Immutable;
using System.Drawing;
using HGC.AOC.Common;

namespace HGC.AOC._2026._10;

public class Part2 : ISolution
{
    public object? Answer(ProgressReporter progress)
    {
        var maps = new List<Map>();
        var robots = new List<Point>();
        var walls = new HashSet<Point>();
        var homes = new List<Point>();
        var y = 0;

        foreach (var line in this.ReadInputLines())
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                maps.Add(new Map(robots.ToArray(), walls, homes.ToArray()));
                robots = new List<Point>();;
                walls = new HashSet<Point>();
                homes = new List<Point>();
                y = 0;
                continue;
            }

            for (var x = 0; x < line.Length; ++x)
            {
                switch (line[x])
                {
                    case '#':
                        walls.Add(new Point(x, y));
                        break;
                    case '@':
                        robots.Add(new Point(x, y));
                        break;
                    case 'S':
                        homes.Add(new Point(x, y));
                        break;
                }
            }

            ++y;
        }
        
        maps.Add(new Map(robots.ToArray(), walls, homes.ToArray()));
        
        var completed = 0;
        return maps
            .AsParallel()
            .Select(map =>
            {
                var count = InstructionCount(map);
                var done = Interlocked.Increment(ref completed);
                progress.Report($"{done}/{maps.Count} maps", done, maps.Count);
                return count;
            }).Product();
    }

    bool IsComplete(Point[] robots, Point[] homes)
    {
        for (var i = 0; i < robots.Length; ++i)
        {
            if (!robots[i].Equals(homes[i]))
            {
                return false;
            }
        }

        return true;
    }

    long InstructionCount(Map map)
    {
        var pathDistances = new List<Dictionary<Point, int>>();

        int HScore(Point[] robots, Point[] homes)
        {
            // Assumption that robots appear in the same order as their homes 
            return robots.Select((r, i) => pathDistances[i][r]).Max();
        }
        
        for (var i = 0; i < map.Robots.Length; ++i)
        {
            var cache = new Dictionary<Point, int>
            {
                [map.Homes[i]] = 0
            };
            pathDistances.Add(cache);

            var frontier = new List<Point> { map.Homes[i] };

            while (frontier.Count > 0)
            {
                var newFrontier = new List<Point>();
                foreach (var p in frontier)
                {
                    foreach (var n in GetNeighbours(p, map.Walls))
                    {
                        if (!cache.ContainsKey(n))
                        {
                            cache[n] = cache[p] + 1;
                            newFrontier.Add(n);
                        }
                    }
                }

                frontier = newFrontier;
            }
        }
        
        var openSet = new PriorityQueue<Point[], int>();

        var start = map.Robots.ToArray();
        openSet.Enqueue(start, HScore(start, map.Homes));
        
        var gScore = new Dictionary<Point[], int>(RobotsComparer.Instance);
        gScore[start] = 0;

        while (openSet.Count > 0)
        {
            var current = openSet.Dequeue();
            if (IsComplete(current, map.Homes))
            {
                return gScore[current];
            }

            foreach (var neighbour in GetNeighbours(current, map.Walls))
            {
                var tentativeGScore = gScore[current] + 1;
                if (tentativeGScore < gScore.GetValueOrDefault(neighbour, Int32.MaxValue))
                {
                    gScore[neighbour] = tentativeGScore;
                    openSet.Enqueue(neighbour, tentativeGScore + HScore(neighbour, map.Homes));
                }
            }
        }

        return int.MaxValue;
    }

    IEnumerable<Point> GetNeighbours(Point p, HashSet<Point> walls)
    {
        if (!walls.Contains(p with { X = p.X - 1 })) yield return p with { X = p.X - 1 };
        if (!walls.Contains(p with { X = p.X + 1 })) yield return p with { X = p.X + 1 };
        if (!walls.Contains(p with { Y = p.Y - 1 })) yield return p with { Y = p.Y - 1 };
        if (!walls.Contains(p with { Y = p.Y + 1 })) yield return p with { Y = p.Y + 1 };
    }

    IEnumerable<Point[]> GetNeighbours(Point[] robots, HashSet<Point> walls)
    {
        yield return robots.Select(r =>
            {
                var newR = r with { X = r.X + 1 };
                return walls.Contains(newR) ? r : newR;
            }).ToArray();
        yield return robots.Select(r =>
            {
                var newR = r with { Y = r.Y + 1 };
                return walls.Contains(newR) ? r : newR;
            }).ToArray();
        yield return robots.Select(r =>
            {
                var newR = r with { X = r.X - 1 };
                return walls.Contains(newR) ? r : newR;
            }).ToArray();
        yield return robots.Select(r =>
            {
                var newR = r with { Y = r.Y - 1 };
                return walls.Contains(newR) ? r : newR;
            }).ToArray();
    }
    
    sealed class RobotsComparer : IEqualityComparer<Point[]>
    {
        public static readonly RobotsComparer Instance = new();

        public bool Equals(Point[]? a, Point[]? b) =>
            ReferenceEquals(a, b) || (a is not null && b is not null && a.AsSpan().SequenceEqual(b));

        public int GetHashCode(Point[] robots)
        {
            var hash = new HashCode();
            foreach (var p in robots) hash.Add(p);
            return hash.ToHashCode();
        }
    }

    struct Map
    {
        public Map(Point[] robots, HashSet<Point> walls, Point[] homes)
        {
            Robots = robots;
            Walls = walls;
            Homes = homes;
        }

        public Point[] Robots { get; init; }
        public HashSet<Point> Walls { get; }
        public Point[] Homes { get; }
    }
}