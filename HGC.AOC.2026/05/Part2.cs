using System.ComponentModel;
using System.Runtime.InteropServices.JavaScript;
using System.Text.RegularExpressions;
using HGC.AOC.Common;

namespace HGC.AOC._2026._05;

public class Part2 : ISolution
{
    public object? Answer(ProgressReporter progress)
    {
        var instructions = this.ReadInput().SplitBySpaces()
            .Select(ParseInstruction).ToList();

        var reachable = new HashSet<string> { "0" };
        var untested = new List<string> { "0" };

        var i = 0;
        while (untested.Count != 0)
        {
            var newUntested = new List<string>();
            foreach (var value in untested)
            {
                foreach (var instr in instructions)
                {
                    var newValue = instr.Apply(value);
                    if (newValue.Length <= 4)
                    {
                        if (reachable.Add(newValue))
                        {
                            newUntested.Add(newValue);
                            progress.Report(newValue, ++i, 10000);
                        }
                    }
                }
            }

            untested = newUntested;
        }

        return reachable.Select(Int64.Parse).Sum();
    }

    static readonly Regex ReplacePattern = new(@"\[([0-9])->([0-9])\]");
    static readonly Regex DividePattern = new(@"\[/([0-9])\]");
    static readonly Regex MultiplyPattern = new(@"\[\*([0-9])\]");
    static readonly Regex AppendPattern = new(@"\[([0-9])\]");

    IInstruction ParseInstruction(string str)
    {
        if (str == "[bksp]")
        {
            return new BackspaceInstruction();
        }
        
        if (str == "[oct]")
        {
            return new OctalInstruction();
        }

        var match = ReplacePattern.Match(str);
        if (match.Success)
        {
            return new ReplaceInstruction(match.Groups[1].Value, match.Groups[2].Value);
        }
        
        match = DividePattern.Match(str);
        if (match.Success)
        {
            return new DivideInstruction(match.Groups[1].Value);
        }
        
        match = MultiplyPattern.Match(str);
        if (match.Success)
        {
            return new MultiplyInstruction(match.Groups[1].Value);
        }
        
        match = AppendPattern.Match(str);
        if (match.Success)
        {
            return new AppendInstruction(match.Groups[1].Value);
        }

        throw new InvalidOperationException("Unrecognised instruction " + str);
    }
    
    interface IInstruction
    {
        string Apply(string display);
    }

    class AppendInstruction(string value) : IInstruction
    {
        public string Apply(string display)
        {
            if (display == "0")
            {
                return value;
            }

            return display + value;
        }
    }

    class MultiplyInstruction(string value) : IInstruction
    {
        readonly int value = Int32.Parse(value);

        public string Apply(string display)
        {
            return (Int64.Parse(display) * value).ToString();
        }
    }
    
    class DivideInstruction(string value) : IInstruction
    {
        readonly int value = Int32.Parse(value);

        public string Apply(string display)
        {
            return (Int64.Parse(display) / value).ToString();
        }
    }

    class ReplaceInstruction(string from, string to) : IInstruction
    {
        public string Apply(string display)
        {
            return display.Replace(from, to);
        }
    }

    class OctalInstruction : IInstruction
    {
        public string Apply(string display)
        {
            return System.Convert.ToString(Int64.Parse(display), 8);
        }
    }

    class BackspaceInstruction : IInstruction
    {
        public string Apply(string display)
        {
            if (display.Length == 1)
            {
                return "0";
            }
            
            return display[..^1];
        }
    }
}