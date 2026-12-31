using Rekliq.Core.Engine;

namespace Rekliq.App.Services;

public sealed record AppSettings
{
    public string Language { get; init; } = "en";
    public string? OsuFolder { get; init; }
    public string? LazerFolder { get; init; }
    public string OutputFolder { get; init; } = AppInfo.DefaultOutputFolder;
    public bool DownloadMaps { get; init; } = true;
    public bool CheckUpdates { get; init; } = true;
    public bool LowPriority { get; init; } = true;
    public int Width { get; init; } = 1920;
    public int Height { get; init; } = 1080;
    public int Fps { get; init; } = 60;
    public VideoQuality Quality { get; init; } = VideoQuality.Recommended;
    public bool UseGraphicsCard { get; init; } = true;
    public int BackgroundDim { get; init; } = 70;
    public string Skin { get; init; } = "default";
    public int CursorSize { get; init; } = 100;
    public InterfaceStyle Interface { get; init; } = InterfaceStyle.Full;
    public bool ShowPp { get; init; } = true;
    public bool ShowKeys { get; init; } = true;
    public bool ShowHits { get; init; }
    public int MusicVolume { get; init; } = 50;
    public int HitsoundVolume { get; init; } = 50;
    public bool Storyboard { get; init; }
    public bool ShowResults { get; init; } = true;
    public bool OpenFolderWhenDone { get; init; }
}
