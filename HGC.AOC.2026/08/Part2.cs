using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Text.RegularExpressions;
using HGC.AOC.Common;

namespace HGC.AOC._2026._08;

public class Part2 : ISolution
{
    // const string Seed = "abcde";
    // const long Start = 60L + 100000000000000L;
    // const int Length = 8;
    
    const string Seed = "bvdhtkmq";
    const long Start = 1351L + 100000000000000L;
    const int Length = 16;
    
    public object? Answer()
    {
        var lengths = new List<long>();
        var length = Seed.Length * 1L;
        lengths.Add(length);
        for (var step = 1; length < Start + Length; ++step)
        {
            length += step;
            lengths.Add(length);
        }

        char CharAtPosition(long pos)
        {
            if (pos < Seed.Length)
            {
                return Seed[(int) pos];
            }

            var step = lengths.FindLastIndex(x => x <= pos);
            var distanceFromStepStart = pos - lengths[step];
            var sourcePos = step + step - distanceFromStepStart;
            return CharAtPosition(sourcePos);
        }

        var builder = new StringBuilder();
        for (var i = 0; i < Length; ++i)
        {
            var next = CharAtPosition(Start + i - 1);
            builder.Append(next);
            Console.Write(next);
        }
        Console.WriteLine();
        return builder.ToString();
    }
}