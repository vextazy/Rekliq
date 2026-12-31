namespace Rekliq.Core.Engine;

public sealed class RemainingTime
{
    private const int MinPercent = 3;
    private static readonly TimeSpan MinTime = TimeSpan.FromSeconds(3);
    private (int Percent, TimeSpan Time)? first;

    public TimeSpan? Update(int percent, TimeSpan time)
    {
        if (first is not { } start)
        {
            first = (percent, time);
            return null;
        }

        var done = percent - start.Percent;
        var spent = time - start.Time;
        return done < MinPercent || spent < MinTime || percent >= 100 ? null : spent / done * (100 - percent);
    }
}
