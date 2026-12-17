using System.Linq.Expressions;
using HGC.AOC.Common;

namespace HGC.AOC._2026._11;

public class Part1 : ISolution
{
    public object? Answer()
    {
        var instructions = new List<Expression>();
        var accExp = Expression.Parameter(typeof(long), "acc");
        
        foreach (var line in this.ReadInputLines())
        {
            var inst = line;
            if (line.Contains("if"))
            {
                var parts = line.Split(" if ");
                inst = parts[0];
                var cond = parts[1];
                parts = cond.SplitBySpaces();
                var comparator = Expression.Constant(Int64.Parse(parts[2]));
                var comparison = (parts[1] == "<")
                    ? Expression.LessThan(accExp, comparator)
                    : Expression.GreaterThan(accExp, comparator);
                var instruction = ParseInstruction(accExp, inst);
                instructions.Add(Expression.Condition(comparison, instruction, accExp));
            }
            else
            {
                instructions.Add(ParseInstruction(accExp, inst));
            }
        }

        var function = Expression.Lambda<Func<long, long>>(
            Expression.Block(instructions), accExp).Compile();

        var result = function.Invoke(499);
        return result;
    }

    BinaryExpression ParseInstruction(ParameterExpression accExp, string inst)
    {
        var parts = inst.SplitBySpaces();
        if (parts[3] == "+")
        {
            return Expression.AddAssign(accExp, Expression.Constant(Int64.Parse(parts[4])));
        }
        return Expression.Assign(accExp,
                Expression.Subtract(Expression.Constant(Int64.Parse(parts[2])), accExp));
    }
}