using CommunityToolkit.Mvvm.ComponentModel;
using Rekliq.App.Localization;
using Rekliq.Core.Engine;
using Rekliq.Core.Osu;
using Rekliq.Core.Replays;

namespace Rekliq.App.ViewModels;

public enum ItemState
{
    FindingMap,
    DownloadingMap,
    Ready,
    MapMissing,
    WrongMode,
    Rendering,
    Failed,
    Done
}

public sealed partial class ReplayItem(Replay replay, Texts texts) : ObservableObject
{
    private static readonly TimeSpan EarlyEnd = TimeSpan.FromSeconds(1);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(FullTitle), nameof(Status))]
    private Beatmap? beatmap;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    private ItemState state = ItemState.FindingMap;

    [ObservableProperty]
    private ItemProblem problem;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    private int progress;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    private Texts texts = texts;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    private double? rangeStart;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    private double? rangeEnd;

    public Replay Replay { get; } = replay;
    public string? VideoPath { get; set; }
    public long VideoBytes { get; set; }
    public double PreviewSeconds { get; set; }
    public string Mods { get; } = replay.Mods.Text;
    public string Title => Beatmap?.DisplayName ?? Path.GetFileNameWithoutExtension(Replay.FilePath);
    public string FullTitle => Beatmap is { } map ? $"{map.Artist}: {map.DisplayName}" : Title;
    public string Detail => FormattableString.Invariant($"{Replay.Player}, {Replay.Accuracy * 100:0.00}%");
    public string VideoName => Beatmap is { } map ? $"{map.Artist} - {map.DisplayName} - {Replay.Player}" : Title;
    public MapTiming Timing { get; set; } = MapTiming.Unknown;
    public double FirstMoment => Timing.FirstMoment(Replay.Mods).TotalSeconds;
    public bool EndsEarly => Replay.End is { } end && Beatmap is { } map && end < map.Length - EarlyEnd;
    public double PlaySeconds => (EndsEarly ? Replay.End : Beatmap?.Length)?.TotalSeconds ?? 0;
    public bool HasRange => RangeStart is not null || RangeEnd is not null;
    public double Speed => Replay.Mods.Speed;

    public TimeSpan VideoLength
    {
        get
        {
            var seconds = (RangeEnd ?? PlaySeconds) - (RangeStart ?? FirstMoment);
            return TimeSpan.FromSeconds(Math.Max(0, seconds) / Speed);
        }
    }

    public RenderRange? Range
    {
        get
        {
            if (!HasRange && !EndsEarly) return null;
            return CreateRange(RangeStart ?? 0, RangeEnd ?? (EndsEarly ? PlaySeconds : null));
        }
    }

    public RenderRange CreateRange(double start, double? end) =>
        new(TimeSpan.FromSeconds(start), end is { } value ? TimeSpan.FromSeconds(value) : null, Replay.Mods, Timing);

    public bool CanRender => State is ItemState.Ready or ItemState.Failed;

    public string Status => State switch
    {
        ItemState.FindingMap => Texts.FindingMap,
        ItemState.DownloadingMap => Texts.DownloadingMap,
        ItemState.MapMissing => Texts.MapMissing,
        ItemState.WrongMode => Texts.WrongMode,
        ItemState.Rendering => $"{Progress}%",
        ItemState.Failed => Texts.Failed,
        ItemState.Done when VideoBytes > 0 => $"{Clock(VideoLength)}, {FileSize(VideoBytes)}",
        _ => Clock(VideoLength)
    };

    public override string ToString() => Title;

    public static string FileSize(long bytes)
    {
        var megabytes = bytes / 1024.0 / 1024.0;
        return megabytes >= 1000 ? FormattableString.Invariant($"{megabytes / 1024:0.0} GB")
            : megabytes >= 10 ? FormattableString.Invariant($"{megabytes:0} MB")
            : FormattableString.Invariant($"{Math.Max(0.1, megabytes):0.0} MB");
    }

    public static string Clock(TimeSpan time) => FormattableString.Invariant($"{(int)time.TotalMinutes}:{time.Seconds:00}");
}
