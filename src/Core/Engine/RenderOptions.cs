namespace Rekliq.Core.Engine;

public enum VideoQuality
{
    SmallerFile,
    Recommended,
    Best
}

public enum InterfaceStyle
{
    Full,
    Minimal,
    Hidden
}

public sealed record RenderOptions
{
    public int Width { get; init; } = 1920;
    public int Height { get; init; } = 1080;
    public int Fps { get; init; } = 60;
    public string Encoder { get; init; } = Encoders.Software;
    public int BackgroundDim { get; init; } = 70;
    public string Skin { get; init; } = "default";
    public string SkinsFolder { get; init; } = "";
    public int CursorSize { get; init; } = 100;
    public InterfaceStyle Interface { get; init; } = InterfaceStyle.Full;
    public bool ShowPp { get; init; } = true;
    public bool ShowKeys { get; init; } = true;
    public bool ShowHits { get; init; }
    public int MusicVolume { get; init; } = 50;
    public int HitsoundVolume { get; init; } = 50;
    public VideoQuality Quality { get; init; } = VideoQuality.Recommended;
    public bool Storyboard { get; init; }
    public bool ShowResults { get; init; } = true;
}
