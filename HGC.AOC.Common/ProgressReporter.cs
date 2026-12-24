namespace HGC.AOC.Common;

public abstract class ProgressReporter
{
    public abstract void Report(string description, int amount, int target);

    public static readonly ProgressReporter NoOp = new NoOpReporter();
    
    class NoOpReporter : ProgressReporter
    {
        public override void Report(string description, int amount, int target)
        {
        }
    }
}