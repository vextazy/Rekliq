namespace Rekliq.Core.Replays;

public sealed record PlayMods(Mods Flags, double Speed, double? ApproachRate, string Text)
{
    public static PlayMods From(Mods flags) => new(flags, flags.SpeedRate(), null, flags.ToShortText());
}
