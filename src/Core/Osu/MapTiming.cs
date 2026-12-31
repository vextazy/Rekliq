using Rekliq.Core.Replays;

namespace Rekliq.Core.Osu;

public sealed record MapTiming(TimeSpan FirstObject, double ApproachRate)
{
    public static readonly MapTiming Unknown = new(TimeSpan.Zero, 9);

    public TimeSpan ApproachTime(PlayMods mods)
    {
        var rate = mods.ApproachRate ?? ApproachRate;
        if (mods.Flags.HasFlag(Mods.HardRock)) rate = Math.Min(10, rate * 1.4);
        if (mods.Flags.HasFlag(Mods.Easy)) rate /= 2;
        return TimeSpan.FromMilliseconds(rate < 5 ? 1200 + 120 * (5 - rate) : 1200 - 150 * (rate - 5));
    }

    public TimeSpan FirstMoment(PlayMods mods)
    {
        var moment = FirstObject - ApproachTime(mods);
        return moment > TimeSpan.Zero ? moment : TimeSpan.Zero;
    }
}
