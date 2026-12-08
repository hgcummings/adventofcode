using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Text.RegularExpressions;
using HGC.AOC.Common;

namespace HGC.AOC._2026._08;

public class Part1 : ISolution
{
    // const string Seed = "abcde";
    // const int Start = 60;
    // const int Length = 8;
    
    const string Seed = "bvdhtkmq";
    const int Start = 1351;
    const int Length = 16;
    
    public object? Answer()
    {
        var current = Seed;
        var step = 1;

        while (current.Length < Start + Length)
        {
            // Console.WriteLine($"Step {step}:");
            // Console.WriteLine(current);
            
            var builder = new StringBuilder(current);
            for (var i = 2 * step - 2; i >= step - 1; --i)
            {
                builder.Append(current[i]);
            }

            current = builder.ToString();
            // Console.WriteLine(current);

            ++step;
        }

        return current.Substring(Start - 1, Length);
    }
}