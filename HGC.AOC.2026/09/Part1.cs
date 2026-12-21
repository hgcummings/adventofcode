using HGC.AOC.Common;

namespace HGC.AOC._2026._09;

public class Part1 : ISolution
{
    public object? Answer()
    {
        var board = this.ReadInputLines().Select(line => line.ToList()).ToList();

        bool updated;
        do
        {
            updated = false;
            for (var y = 0; y < board.Count; ++y)
            {
                for (var x = 0; x < board[0].Count; ++x)
                {
                    updated |= TryDetermine(board, x, y);
                }
            }
        } while (updated);

        foreach (var line in board)
        {
            Console.WriteLine(String.Join("", line));
        }

        return PrintTime(board);
    }

    bool TryDetermine(List<List<char>> board, int x, int y)
    {
        if (board[y][x] != '.')
        {
            // Already determined
            return false;
        } 
        
        bool? n = null, e = null, s = null, w = null;

        if (x == 0)
        {
            w = false;
        }
        else
        {
            w = board[y][x - 1] switch
            {
                '#' => false,
                '.' => null,
                '|' => false,
                '-' => true,
                'F' => true,
                '7' => false,
                'L' => true,
                'J' => false
            };
        }
        
        if (x == board[y].Count - 1)
        {
            e = false;
        }
        else
        {
            e = board[y][x + 1] switch
            {
                '#' => false,
                '.' => null,
                '|' => false,
                '-' => true,
                'F' => false,
                '7' => true,
                'L' => false,
                'J' => true
            };
        }
        
        if (y == 0)
        {
            n = false;
        }
        else
        {
            n = board[y - 1][x] switch
            {
                '#' => false,
                '.' => null,
                '|' => true,
                '-' => false,
                'F' => true,
                '7' => true,
                'L' => false,
                'J' => false
            };
        }
        
        if (y == board.Count - 1)
        {
            s = false;
        }
        else
        {
            s = board[y + 1][x] switch
            {
                '#' => false,
                '.' => null,
                '|' => true,
                '-' => false,
                'F' => false,
                '7' => false,
                'L' => true,
                'J' => true
            };
        }

        var neighbours = new[] { n, e, s, w };
        var newValue = neighbours switch
        {
            [_, _, true, true] => '7',
            [_, true, _, true] => '-',
            [_, true, true, _] => 'F',
            [true, _, _, true] => 'J',
            [true, _, true, _] => '|',
            [true, true, _, _] => 'L',
            [false, false, _, _] => '7',
            [false, _, false, _] => '-',
            [false, _, _, false] => 'F',
            [_, false, false, _] => 'J',
            [_, false, _, false] => '|',
            [_, _, false, false] => 'L',
            _ => '.'
        };

        if (newValue == board[y][x])
        {
            return false;
        }

        board[y][x] = newValue;
        return true;
    }

    long PrintTime(List<List<char>> board)
    {
        long total = 0;
        for (var y = 0; y < board.Count; ++y)
        {
            for (var x = 0; x < board[y].Count; ++x)
            {
                var positionFactor = 1 + (1 * y) + (1000 * x);
                total += positionFactor * board[y][x] switch
                {
                    '|' => 2,
                    '-' => 3,
                    'F' => 5,
                    '7' => 7,
                    'L' => 11,
                    'J' => 13,
                    _ => 0
                };
            }
        }

        return total;
    }
}