namespace Rekliq.Core.Replays;

[Flags]
public enum Mods : uint
{
    None = 0,
    NoFail = 1 << 0,
    Easy = 1 << 1,
    TouchDevice = 1 << 2,
    Hidden = 1 << 3,
    HardRock = 1 << 4,
    SuddenDeath = 1 << 5,
    DoubleTime = 1 << 6,
    Relax = 1 << 7,
    HalfTime = 1 << 8,
    Nightcore = 1 << 9,
    Flashlight = 1 << 10,
    SpunOut = 1 << 12,
    Autopilot = 1 << 13,
    Perfect = 1 << 14,
    ScoreV2 = 1 << 29
}

public static class ModsText
{
    private static readonly (Mods Mod, string Short)[] Order =
    [
        (Mods.Easy, "EZ"), (Mods.NoFail, "NF"), (Mods.HalfTime, "HT"), (Mods.Hidden, "HD"),
        (Mods.HardRock, "HR"), (Mods.Nightcore, "NC"), (Mods.DoubleTime, "DT"), (Mods.Perfect, "PF"),
        (Mods.SuddenDeath, "SD"), (Mods.Flashlight, "FL"), (Mods.SpunOut, "SO"), (Mods.Relax, "RX"),
        (Mods.Autopilot, "AP"), (Mods.TouchDevice, "TD"), (Mods.ScoreV2, "V2")
    ];

    public static double SpeedRate(this Mods mods) =>
        mods.HasFlag(Mods.DoubleTime) || mods.HasFlag(Mods.Nightcore) ? 1.5 : mods.HasFlag(Mods.HalfTime) ? 0.75 : 1;

    public static string ToShortText(this Mods mods)
    {
        if (mods.HasFlag(Mods.Nightcore)) mods &= ~Mods.DoubleTime;
        if (mods.HasFlag(Mods.Perfect)) mods &= ~Mods.SuddenDeath;
        return string.Concat(Order.Where(x => mods.HasFlag(x.Mod)).Select(x => x.Short));
    }
}
