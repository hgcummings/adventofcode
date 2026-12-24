using System.ComponentModel;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using HGC.AOC.Common;

namespace HGC.AOC._2026._04;

public class Part2 : ISolution
{
    ProgressReporter Progress;
    
    public object? Answer(ProgressReporter progress)
    {
        Progress = progress;
        var builder = new StringBuilder();
        foreach (var line in this.ReadInputLines())
        {
            builder.Append(line);
        }

        return ShortestRepeatingPattern(builder.ToString());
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
                Progress.Report(String.Join("", candidate), length, line.Length);
                continue;
            }

            return false;
        }

        return true;
    }
}