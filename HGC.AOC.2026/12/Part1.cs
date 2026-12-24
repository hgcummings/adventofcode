using System.Collections.Immutable;
using HGC.AOC.Common;
using Point = System.Drawing.Point;

namespace HGC.AOC._2026._12;

public class Part1 : ISolution
{
    const int Expansions = 8;
    readonly List<Side> AllSides = Enum.GetValuesAsUnderlyingType<Side>()
        .Cast<Side>().OrderBy(s => s.ToString()).ToList();
    
    int RoomSize;
    Dictionary<char, Room> Rooms = new();
    Dictionary<PathKey, long?> PathCosts = new();
    
    public object? Answer(ProgressReporter progress)
    {
        Room currentRoom = null;
        foreach (var line in this.ReadInputLines("input.txt"))
        {
            if (line.StartsWith("Room \""))
            {
                currentRoom = new Room();
                Rooms[line[6]] = currentRoom;
            }
            else if (!String.IsNullOrWhiteSpace(line))
            {
                if (line.Contains('#') || line.Contains('.'))
                {
                    currentRoom.MundaneDef.Add(line);
                }
                else
                {
                    currentRoom.RecursiveDef.Add(line);
                }
            }
        }

        RoomSize = Rooms.First().Value.MundaneDef.Count;
        
        foreach (var room in Rooms)
        {
            for (var i = 0; i < AllSides.Count; ++i)
            {
                for (var j = i + 1; j < AllSides.Count; ++j)
                {
                    var pathCost = FindMundanePath(
                        room.Value.MundaneDef,
                        MidPoint(AllSides[i]),
                        MidPoint(AllSides[j]),
                        ImmutableHashSet<Point>.Empty);
                    
                    PathCosts[new PathKey(0, room.Key, AllSides[i], AllSides[j])] = pathCost;
                    PathCosts[new PathKey(0, room.Key, AllSides[j], AllSides[i])] = pathCost;
                }
            }
        }

        progress.Report(
            $"0: {PathCosts[new PathKey(0, 'T', Side.West, Side.East)]}", 0, Expansions + 1);
        
        for (var level = 1; level <= Expansions; ++level)
        {
            foreach (var room in Rooms)
            {
                for (var i = 0; i < AllSides.Count; ++i)
                {
                    for (var j = i + 1; j < AllSides.Count; ++j)
                    {
                        var pathCost = FindPath(
                            level,
                            room.Value.RecursiveDef,
                            AllSides[i],
                            AllSides[j]);
                    
                        PathCosts[new PathKey(level, room.Key, AllSides[i], AllSides[j])] = 
                            pathCost;
                        PathCosts[new PathKey(level, room.Key, AllSides[j], AllSides[i])] = 
                            pathCost;
                    }
                }
            }

            
            progress.Report(
                $"{level}: {PathCosts[new PathKey(level, 'T', Side.West, Side.East)]}",
                level, Expansions + 1);
        }

        return FindPath(Expansions + 1, Rooms['T'].RecursiveDef, Side.West, Side.East);
    }
    
    Point MidPoint(Side side)
    {
        return side switch
        {
            Side.North => new Point(RoomSize / 2, 0),
            Side.East => new Point(RoomSize - 1, RoomSize / 2),
            Side.South => new Point(RoomSize / 2, RoomSize - 1),
            Side.West => new Point(0, RoomSize / 2)
        };
    }
    
    long? FindPath(int level, List<string> map, Side from, Side to)
    {
        var start = new Location(from, MidPoint(from));
        var end = NextBoundary(MidPoint(to), to);

        return FindRecursivePath(level, map, start, end, ImmutableHashSet<Location>.Empty);
    }

    Location NextBoundary(Point p, Side side)
    {
        return side switch
        {
            Side.North => new Location(Side.South, p with { Y = p.Y - 1 }),
            Side.South => new Location(Side.North, p with { Y = p.Y + 1 }),
            Side.East => new Location(Side.West, p with { X = p.X + 1 }),
            Side.West => new Location(Side.East, p with { X = p.X - 1 })
        };
    }

    long? FindRecursivePath(
        int level,
        List<string> map,
        Location curr,
        Location end,
        ImmutableHashSet<Location> visited)
    {
        if (curr.Equals(end))
        {
            return -1;
        }

        if (curr.P.X < 0 || curr.P.Y < 0 ||
            curr.P.X > RoomSize - 1 || curr.P.Y > RoomSize - 1)
        {
            return null;
        }

        var innerRoom = map[curr.P.Y][curr.P.X];
        return AllSides.Where(s => s != curr.S).Select(s =>
        {
            var newLocation = NextBoundary(curr.P, s);

            if (visited.Contains(newLocation))
            {
                return null;
            }
            
            var pathKey = new PathKey(level - 1, innerRoom, curr.S, s);
            var costToNewLocation = PathCosts[pathKey];
            if (costToNewLocation == null)
            {
                return null;
            }

            return costToNewLocation + 1 +
                   FindRecursivePath(level, map, newLocation, end, visited.Add(curr));
        }).Min();
    }

    struct Location(Side side, Point point)
    {
        public bool Equals(Location other)
        {
            return S == other.S && P.Equals(other.P);
        }

        public override bool Equals(object? obj)
        {
            return obj is Location other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine((int)S, P);
        }

        public Side S { get; } = side;
        public Point P { get; } = point;
    }

    long? FindMundanePath(
        List<string> map,
        Point start,
        Point end,
        ImmutableHashSet<Point> visited)
    {
        if (start.Equals(end))
        {
            return 0;
        }

        var paths = GetNeighbours(start, map)
            .Where(n => map[n.Y][n.X] == '.' && !visited.Contains(n))
            .Select(n => FindMundanePath(map, n, end, visited.Add(start)))
            .Where(p => p != null).ToList();

        if (paths.Count == 0)
        {
            return null;
        }
        
        return 1 + paths.Min();
    }

    IEnumerable<Point> GetNeighbours(Point p, List<string> map)
    {
        if (p.X > 0)
        {
            yield return p with { X = p.X - 1 };
        }

        if (p.Y > 0)
        {
            yield return p with { Y = p.Y - 1 };
        }

        if (p.Y < map.Count - 1)
        {
            yield return p with { Y = p.Y + 1 };
        }

        if (p.X < map[p.Y].Length - 1)
        {
            yield return p with { X = p.X + 1 };
        }
    }

    class Room
    {
        public List<string> RecursiveDef { get; } = new();
        public List<string> MundaneDef { get; } = new();
    }

    enum Side
    {
        North,
        East,
        South,
        West
    }

    struct PathKey(int level, char roomId, Side from, Side to)
    {
        public bool Equals(PathKey other)
        {
            return Level == other.Level && RoomId == other.RoomId && From == other.From && To == other.To;
        }

        public override bool Equals(object? obj)
        {
            return obj is PathKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Level, RoomId, (int)From, (int)To);
        }

        public int Level { get; } = level;
        public char RoomId { get; } = roomId;
        public Side From { get; } = from;
        public Side To { get; } = to;
    }
}

