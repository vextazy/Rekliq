using Rekliq.Core.Osu;
using Rekliq.Core.Replays;

namespace Rekliq.Core.Engine;

public sealed record RenderRange(TimeSpan Start, TimeSpan? End, PlayMods Mods, MapTiming Timing)
{
    public TimeSpan Start { get; } = Later(Start, Timing.FirstMoment(Mods));
    public TimeSpan? Length => (End - Start) / Mods.Speed;

    // danser starts recording a bit before -start. This is how much has to be cut off the beginning.
    public TimeSpan LeadIn(int fps)
    {
        var beforeFirst = Later(Timing.FirstObject - Start, TimeSpan.Zero);
        var seconds = 1 + (Timing.ApproachTime(Mods) - beforeFirst).TotalSeconds / Mods.Speed;
        return TimeSpan.FromSeconds(Math.Ceiling(seconds * fps - 0.001) / fps);
    }

    private static TimeSpan Later(TimeSpan first, TimeSpan second) => first > second ? first : second;
}
