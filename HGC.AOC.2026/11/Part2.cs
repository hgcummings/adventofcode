using HGC.AOC.Common;

namespace HGC.AOC._2026._11;

public class Part2 : ISolution
{
    struct Instruction(Func<LongRange, LongRange> operation, long? greaterThan, long? lessThan)
    {
        public Func<LongRange, LongRange> Operation { get; } = operation;
        public long? GreaterThan { get; } = greaterThan;
        public long? LessThan { get; } = lessThan;
    }

    public object? Answer(ProgressReporter progress)
    {
        var instructions = new List<Instruction>();

        foreach (var line in this.ReadInputLines().Reverse())
        {
            Func<LongRange, LongRange> operation;
            var parts = line.SplitBySpaces();
            if (parts[3] == "+")
            {
                var constant = Int64.Parse(parts[4]);
                operation = range => LongRange.FromToExclusive(
                    range.From - constant,
                    range.ToExc - constant);
            }
            else
            {
                var constant = Int64.Parse(parts[2]);
                operation = range => LongRange.FromToExclusive(
                    constant - range.ToExc + 1,
                    constant - range.From + 1
                );
            }

            long? gt = null;
            long? lt = null;
            if (parts.Length > 5)
            {
                var comparator = Int64.Parse(parts[8]);
                if (parts[7] == ">")
                {
                    gt = comparator;
                }
                else
                {
                    lt = comparator;
                }
            }

            instructions.Add(new Instruction(operation, gt, lt));
        }

        var values = new List<LongRange> { LongRange.FromLength(2026, 1) };

        var idx = 0;
        foreach (var inst in instructions)
        {
            values = values.SelectMany<LongRange, LongRange>(output =>
            {
                var input = inst.Operation(output);

                if (inst.GreaterThan.HasValue)
                {
                    return
                    [
                        LongRange.FromToExclusive(
                            Math.Max(inst.GreaterThan.Value + 1, input.From),
                            input.ToExc),
                        LongRange.FromToExclusive(
                            output.From,
                            Math.Min(inst.GreaterThan.Value + 1, output.ToExc))
                    ];
                }

                if (inst.LessThan.HasValue)
                {
                    return
                    [
                        LongRange.FromToExclusive(
                            input.From,
                            Math.Min(inst.LessThan.Value + 1, input.ToExc)),
                        LongRange.FromToExclusive(
                            Math.Max(inst.LessThan.Value, output.From),
                            output.ToExc)
                    ];
                }

                return [input];
            }).Where(r => r.ToExc > r.From).OrderBy(v => v.From).ToList();

            for (var i = 0; i < values.Count - 1; ++i)
            {
                if (values[i].ToExc >= values[i + 1].From)
                {
                    values[i] = LongRange.FromToExclusive(values[i].From, Math.Max(values[i + 1]
                        .ToExc, values[i].ToExc));
                    values.RemoveAt(i+1);
                }
            }
            progress.Report(idx.ToString(), ++idx, instructions.Count);
        }

        return values.Sum(r => r.ToExc - r.From);
    }
}