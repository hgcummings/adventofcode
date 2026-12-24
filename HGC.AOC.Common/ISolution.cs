namespace HGC.AOC.Common;

public interface ISolution
{
    public object? Answer()
    {
        return Answer(ProgressReporter.NoOp);
    }

    public object? Answer(ProgressReporter progress)
    {
        return Answer();
    }
}