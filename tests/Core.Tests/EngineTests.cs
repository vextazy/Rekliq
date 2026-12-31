using System.Text.Json;
using Rekliq.Core.Engine;
using Rekliq.Core.Osu;
using Rekliq.Core.Replays;

namespace Rekliq.Tests;

public class EngineTests
{
    [Theory]
    [InlineData(InterfaceStyle.Full, true, true)]
    [InlineData(InterfaceStyle.Minimal, false, true)]
    [InlineData(InterfaceStyle.Hidden, false, false)]
    public void InterfaceStyleHidesElements(InterfaceStyle style, bool details, bool basics)
    {
        var options = new RenderOptions { Interface = style, ShowHits = true, CursorSize = 150 };
        using var json = JsonDocument.Parse(EngineSettings.Build(options, Path.GetTempPath()));
        bool Shown(string name) => json.RootElement.GetProperty("Gameplay").GetProperty(name).GetProperty("Show").GetBoolean();
        Assert.All(new[] { "HpBar", "HitErrorMeter", "Mods" }, x => Assert.Equal(details, Shown(x)));
        Assert.All(new[] { "Score", "ComboCounter", "PPCounter", "KeyOverlay", "HitCounter" }, x => Assert.Equal(basics, Shown(x)));
        Assert.Equal(1.5, json.RootElement.GetProperty("Skin").GetProperty("Cursor").GetProperty("Scale").GetDouble());
    }

    [Fact]
    public void EstimatesRemainingTime()
    {
        var remaining = new RemainingTime();
        Assert.Null(remaining.Update(0, TimeSpan.FromSeconds(4)));
        Assert.Null(remaining.Update(2, TimeSpan.FromSeconds(8)));
        Assert.Equal(TimeSpan.FromSeconds(80), remaining.Update(20, TimeSpan.FromSeconds(24)));
        Assert.Null(remaining.Update(100, TimeSpan.FromSeconds(104)));
    }

    [Theory]
    [InlineData("panic: parsing ReplayData: decompressing", EngineError.ReplayDamaged)]
    [InlineData("av_interleaved_write_frame(): No space left on device", EngineError.DiskFull)]
    [InlineData("[vost#0:0/h264_nvenc] Error while opening encoder", EngineError.Encoder)]
    [InlineData("Progress: 10%", null)]
    public void FindsCauseOfFailure(string line, EngineError? expected) => Assert.Equal(expected, ReplayEngine.FindCause(line));

    [Fact]
    public void CalculatesLeadInFromMapTiming()
    {
        var timing = OsuFile.ReadTiming(
            "[Difficulty]\r\nOverallDifficulty:9\r\nApproachRate:9.8\r\n" +
            "[HitObjects]\r\n1,2,1279,1,0\r\n1,2,9000,1,0\r\n");
        Assert.Equal(new MapTiming(TimeSpan.FromMilliseconds(1279), 9.8), timing);

        var middle = new RenderRange(TimeSpan.FromSeconds(100), TimeSpan.FromSeconds(106), PlayMods.From(Mods.DoubleTime), timing);
        Assert.Equal(80 / 60.0, middle.LeadIn(60).TotalSeconds, 5);
        Assert.Equal(4, middle.Length!.Value.TotalSeconds, 5);

        var beginning = new RenderRange(TimeSpan.Zero, null, PlayMods.From(Mods.None), timing);
        Assert.Equal(0.799, beginning.Start.TotalSeconds, 5);
        Assert.Equal(1, beginning.LeadIn(60).TotalSeconds, 5);
        Assert.Null(beginning.Length);
    }

    [Fact]
    public void ReadsProgress()
    {
        Assert.Equal(42, ReplayEngine.ParseProgress("2026/12/30 16:38:12 Progress: 42%, Speed: 25.34x, ETA: 0s"));
        Assert.Null(ReplayEngine.ParseProgress("Loading"));
    }

    [Fact]
    public void BuildsEngineSettings()
    {
        var options = new RenderOptions
        {
            Width = 1080,
            Height = 1920,
            BackgroundDim = 150,
            MusicVolume = 80,
            HitsoundVolume = 0,
            Quality = VideoQuality.Best,
            ShowResults = false
        };
        var root = JsonDocument.Parse(EngineSettings.Build(options, Path.GetTempPath())).RootElement;
        Assert.Equal(1, root.GetProperty("Playfield").GetProperty("Background").GetProperty("Dim").GetProperty("Normal").GetDouble());
        Assert.Equal(0, root.GetProperty("Audio").GetProperty("SampleVolume").GetDouble());
        Assert.Equal(0.8, root.GetProperty("Audio").GetProperty("MusicVolume").GetDouble());
        Assert.Equal(14, root.GetProperty("Recording").GetProperty("libx264").GetProperty("CRF").GetInt32());
        Assert.Equal("libx264", root.GetProperty("Recording").GetProperty("Encoder").GetString());
        Assert.False(root.GetProperty("Gameplay").GetProperty("ShowResultsScreen").GetBoolean());
        Assert.False(root.GetProperty("Gameplay").GetProperty("Boundaries").GetProperty("Enabled").GetBoolean());
    }
}
