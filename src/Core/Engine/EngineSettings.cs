using System.Text.Json;

namespace Rekliq.Core.Engine;

public static class EngineSettings
{
    private const double MinCursorScale = 0.1;

    public static string Build(RenderOptions options, string songsFolder, RenderRange? range = null)
    {
        var show = (bool value) => new { Show = value };
        var portrait = options.Height > options.Width;
        var endsEarly = range?.End is not null;
        var full = options.Interface == InterfaceStyle.Full;
        var visible = options.Interface != InterfaceStyle.Hidden;
        var cursor = Math.Max(MinCursorScale, options.CursorSize / 100.0);
        var dim = Math.Clamp(options.BackgroundDim, 0, 100) / 100.0;

        return JsonSerializer.Serialize(new
        {
            General = new
            {
                OsuSongsDir = songsFolder,
                OsuSkinsDir = options.SkinsFolder,
                OsuReplaysDir = songsFolder,
                DiscordPresenceOn = false
            },
            Graphics = new { Fullscreen = false, WindowWidth = 1280, WindowHeight = 720, ShowFPS = false, VSync = true },
            Audio = new { MusicVolume = Volume(options.MusicVolume), SampleVolume = Volume(options.HitsoundVolume) },
            Gameplay = new
            {
                PPCounter = show(visible && options.ShowPp),
                KeyOverlay = show(visible && options.ShowKeys),
                HitCounter = new
                {
                    Show = visible && options.ShowHits,
                    Color100 = Color(110, 0.6),
                    Color50 = Color(35, 0.7),
                    ColorMiss = Color(0, 0.75)
                },
                Score = show(visible),
                ComboCounter = show(visible),
                HitErrorMeter = show(full),
                Mods = show(full),
                ShowWarningArrows = full,
                StrainGraph = show(false),
                ScoreBoard = show(false),
                AimErrorMeter = show(false),
                HpBar = show(full && !portrait),
                Boundaries = new { Enabled = false },
                ShowResultsScreen = options.ShowResults && !endsEarly
            },
            Skin = new
            {
                UseColorsFromSkin = true,
                UseBeatmapColors = false,
                Cursor = new { UseSkinCursor = true, Scale = cursor, TrailScale = cursor }
            },
            Objects = new
            {
                Colors = new
                {
                    UseComboColors = true,
                    UseSkinComboColors = true,
                    UseBeatmapComboColors = false,
                    Color = new { EnableRainbow = false }
                }
            },
            Playfield = new
            {
                LeadInTime = range is null ? 1 : 0,
                LeadInHold = 0,
                // The default fade out would darken the end of a fragment.
                FadeOutTime = endsEarly ? 0 : 5,
                SeizureWarning = new { Enabled = false },
                Logo = new { Enabled = false },
                Background = new
                {
                    LoadStoryboards = options.Storyboard,
                    LoadVideos = options.Storyboard,
                    Parallax = new { Enabled = false },
                    Dim = new { Intro = dim, Normal = dim, Breaks = dim }
                }
            },
            Recording = Recording(options, range)
        });
    }

    private static Dictionary<string, object> Recording(RenderOptions options, RenderRange? range)
    {
        var (setting, value) = Encoders.QualityOf(options.Encoder, options.Quality);
        var encoder = new Dictionary<string, object> { [setting] = value };
        if (range is not null) encoder["AdditionalOptions"] = Encoders.KeyFrameAt(options.Encoder, range.LeadIn(options.Fps));
        return new Dictionary<string, object>
        {
            ["FrameWidth"] = options.Width,
            ["FrameHeight"] = options.Height,
            ["FPS"] = options.Fps,
            ["Encoder"] = options.Encoder,
            ["Container"] = "mp4",
            ["OutputDir"] = "videos",
            [options.Encoder] = encoder
        };
    }

    private static object Color(int hue, double saturation) => new { Hue = hue, Saturation = saturation, Value = 1 };

    private static double Volume(int percent) => Math.Clamp(percent, 0, 100) / 100.0;
}
