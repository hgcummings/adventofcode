using System.Collections.Immutable;
using System.Drawing;
using HGC.AOC.Common;

namespace HGC.AOC._2026._10;

public class Part1 : ISolution
{
    public object? Answer()
    {
        var maps = new List<Map>();
        var robots = ImmutableList<Point>.Empty;
        var walls = ImmutableList<Point>.Empty;
        var homes = ImmutableList<Point>.Empty;
        var y = 0;

        foreach (var line in this.ReadInputLines())
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                maps.Add(new Map(robots, walls, homes));
                robots = ImmutableList<Point>.Empty;
                walls = ImmutableList<Point>.Empty;
                homes = ImmutableList<Point>.Empty;
                y = 0;
                continue;
            }

            for (var x = 0; x < line.Length; ++x)
            {
                switch (line[x])
                {
                    case '#':
                        walls = walls.Add(new Point(x, y));
                        break;
                    case '@':
                        robots = robots.Add(new Point(x, y));
                        break;
                    case 'S':
                        homes = homes.Add(new Point(x, y));
                        break;
                }
            }

            ++y;
        }
        
        maps.Add(new Map(robots, walls, homes));

        return maps.Product(InstructionCount);
    }

    long InstructionCount(Map map)
    {
        var queue = new Queue<Tuple<Map, long>>();
        var discovered = new HashSet<Map>();

        queue.Enqueue(new (map, 0));

        while (queue.Count > 0)
        {
            var (state, steps) = queue.Dequeue();
            var robotToMove = state.Robots.Where(r => !state.Homes.Contains(r))
                .Cast<Point?>().FirstOrDefault();
            if (robotToMove == null)
            {
                Console.WriteLine(steps);
                return steps;
            }

            var robot = robotToMove.Value;

            foreach (var neighbour in GetNeighbours(robot))
            {
                if (!map.Walls.Contains(neighbour))
                {
                    var next = new Map(
                        state.Robots.Replace(robot, neighbour),
                        state.Walls,
                        state.Homes);

                    if (discovered.Add(next))
                    {
                        queue.Enqueue(new (next, steps + 1));
                    }
                }
            }
        }

        return int.MaxValue;
    }

    IEnumerable<Point> GetNeighbours(Point point)
    {
        yield return point with { Y = point.Y - 1 };
        yield return point with { X = point.X + 1 };
        yield return point with { Y = point.Y + 1 };
        yield return point with { X = point.X - 1 };
    }

    struct Map
    {
        public bool Equals(Map other) =>
            Walls.Equals(other.Walls) && Homes.Equals(other.Homes) &&
            ListEquals(Robots, other.Robots);

        public override bool Equals(object? obj) => obj is Map other && Equals(other);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            AddList(ref hash, Robots);
            return hash.ToHashCode();
        }

        private static bool ListEquals<T>(ImmutableList<T>? a, ImmutableList<T>? b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a is null || b is null) return false;
            return a.Count == b.Count && a.SequenceEqual(b);
        }

        private static void AddList<T>(ref HashCode hash, ImmutableList<T>? list)
        {
            if (list is null) { hash.Add(-1); return; }
            hash.Add(list.Count);
            foreach (var item in list)
                hash.Add(item);
        }

        public Map(ImmutableList<Point> robots, ImmutableList<Point> walls, ImmutableList<Point> homes)
        {
            Robots = robots;
            Walls = walls;
            Homes = homes;
        }

        public ImmutableList<Point> Robots { get; }
        public ImmutableList<Point> Walls { get; }
        public ImmutableList<Point> Homes { get; }
    }
}