using System.ComponentModel;
using System.Runtime.InteropServices.JavaScript;
using HGC.AOC.Common;

namespace HGC.AOC._2026._04;

public class Part1 : ISolution
{
    public object? Answer()
    {
        return this.ReadInputLines().Sum(ShortestRepeatingPattern);
    }

    long ShortestRepeatingPattern(string line)
    {
        for (var length = 1;; ++length)
        {
            if (HasRepeatingPatternOfLength(line, length))
            {
                return length;
            }
        }
    }

    bool HasRepeatingPatternOfLength(string line, int length)
    {
        var candidate = ArrayHelpers.InitArray(length, _ => '?');

        for (var i = 0; i < line.Length; ++i)
        {
            if (line[i] == '?')
            {
                continue;
            }

            if (line[i] == candidate[i % length])
            {
                continue;
            }

            if (candidate[i % length] == '?')
            {
                candidate[i % length] = line[i];
                continue;
            }

            return false;
        }

        return true;
    }
}