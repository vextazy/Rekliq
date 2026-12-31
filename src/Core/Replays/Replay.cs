namespace Rekliq.Core.Replays;

public sealed record Replay(
    string FilePath,
    int Mode,
    string BeatmapHash,
    string Player,
    double Accuracy,
    int MaxCombo,
    int Misses,
    PlayMods Mods,
    DateTime PlayedAt,
    TimeSpan? End = null)
{
    public bool IsStandard => Mode == 0;
}
