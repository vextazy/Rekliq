using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Rekliq.Core.Engine;

public sealed partial class ReplayEngine(string folder, string songsFolder)
{
    private const int KeptLogLines = 40;
    private const int KeptErrorLines = 20;
    private readonly SemaphoreSlim gate = new(1, 1);

    public bool IsAvailable => File.Exists(CommandLinePath);
    public string FfmpegPath => Path.Combine(folder, "ffmpeg", "ffmpeg.exe");
    private string CommandLinePath => Path.Combine(folder, "danser-cli.exe");

    // danser keeps its own map database, which still lists maps from a work folder we already cleared.
    public void ForgetMaps()
    {
        foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" }) FileCleanup.TryDelete(Path.Combine(folder, "danser.db" + suffix));
    }

    public async Task<byte[]> CaptureFrameAsync(string replay, TimeSpan time, RenderOptions options, CancellationToken cancel)
    {
        var name = NewName();
        var output = Path.Combine(folder, "screenshots", name + ".png");
        try
        {
            Directory.CreateDirectory(songsFolder);
            await RunAsync(["-ss=" + Seconds(time), .. Common(replay, name, options)], null, false, cancel);
            if (!File.Exists(output)) throw new EngineException(EngineError.Failed);
            return await File.ReadAllBytesAsync(output, cancel);
        }
        finally
        {
            FileCleanup.TryDelete(output);
        }
    }

    public Task RenderAsync(
        string replay, string target, RenderOptions options, RenderRange? range, bool lowPriority,
        IProgress<int>? progress, CancellationToken cancel)
    {
        if (range is null)
            return RecordAsync(target, name => ["-skip", .. Common(replay, name, options)], null, lowPriority, progress, cancel);

        var cut = (range.LeadIn(options.Fps), range.Length);
        return RecordAsync(target, name => [.. Between(range), .. Common(replay, name, options, range)], cut, lowPriority, progress, cancel);
    }

    public Task RenderClipAsync(
        string replay, string target, RenderRange range, RenderOptions options,
        IProgress<int>? progress, CancellationToken cancel) =>
        RecordAsync(target, name => [.. Between(range), .. Common(replay, name, options, range)], null, false, progress, cancel);

    private async Task RecordAsync(
        string target, Func<string, IEnumerable<string>> arguments, (TimeSpan LeadIn, TimeSpan? Length)? cut,
        bool lowPriority, IProgress<int>? progress, CancellationToken cancel)
    {
        var name = NewName();
        var videos = Path.Combine(folder, "videos");
        var output = Path.Combine(videos, name + ".mp4");
        var trimmed = Path.Combine(videos, name + "_cut.mp4");
        try
        {
            Directory.CreateDirectory(songsFolder);
            await RunAsync(["-record", "-preciseprogress", .. arguments(name)], progress, lowPriority, cancel);
            if (!File.Exists(output)) throw new EngineException(EngineError.Failed);
            if (cut is { } part) await CutAsync(output, trimmed, part.LeadIn, part.Length, cancel);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            await Task.Run(() => File.Move(cut is null ? output : trimmed, target), cancel);
        }
        finally
        {
            FileCleanup.TryDelete(output);
            FileCleanup.TryDelete(trimmed);
            FileCleanup.TryDeleteFolder(Path.Combine(videos, name + "_temp"));
        }
    }

    private async Task CutAsync(string source, string target, TimeSpan start, TimeSpan? length, CancellationToken cancel)
    {
        string[] arguments =
        [
            // No re-encoding here, so the cut has to start on the key frame forced by Encoders.KeyFrameAt.
            "-hide_banner", "-loglevel", "error", "-y", "-ss", Seconds(start + TimeSpan.FromMilliseconds(1)), "-i", source,
            .. length is { } limit ? new[] { "-t", Seconds(limit) } : [],
            "-map", "0", "-c", "copy", "-avoid_negative_ts", "make_zero", "-movflags", "+faststart", target
        ];
        var log = new StringBuilder();
        var exit = await ProcessRunner.RunAsync(ProcessRunner.Hidden(FfmpegPath, folder, arguments), line =>
        {
            lock (log) log.AppendLine(line);
        }, false, cancel);
        if (exit != 0 || !File.Exists(target)) throw new EngineException(EngineError.Failed, log.ToString());
    }

    private static IEnumerable<string> Between(RenderRange range)
    {
        yield return "-quickstart";
        yield return "-start=" + Seconds(range.Start);
        if (range.End is { } end) yield return "-end=" + Seconds(end);
    }

    public static int? ParseProgress(string line)
    {
        var match = ProgressPattern().Match(line);
        return match.Success ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : null;
    }

    private void CreateSettings()
    {
        var file = Path.Combine(folder, "settings", "default.json");
        if (File.Exists(file)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "{}");
    }

    public static EngineError? FindCause(string line)
    {
        bool Has(string text) => line.Contains(text, StringComparison.OrdinalIgnoreCase);
        if (Has("Beatmap not found")) return EngineError.BeatmapNotFound;
        if (Has("parsing ReplayData")) return EngineError.ReplayDamaged;
        if (Has("No space left on device")) return EngineError.DiskFull;
        return Has("Error while opening encoder") ? EngineError.Encoder : null;
    }

    private async Task RunAsync(IEnumerable<string> arguments, IProgress<int>? progress, bool lowPriority, CancellationToken cancel)
    {
        if (!IsAvailable) throw new EngineException(EngineError.Missing);

        await gate.WaitAsync(cancel);
        try
        {
            var log = new Queue<string>();
            var errors = new List<string>();
            EngineError? cause = null;
            var sync = new object();
            CreateSettings();
            var info = ProcessRunner.Hidden(CommandLinePath, folder, arguments);
            var exit = await ProcessRunner.RunAsync(info, line =>
            {
                if (ParseProgress(line) is { } percent) progress?.Report(percent);
                lock (sync)
                {
                    cause ??= FindCause(line);
                    if (errors.Count < KeptErrorLines && ErrorPattern().IsMatch(line)) errors.Add(line);
                    log.Enqueue(line);
                    if (log.Count > KeptLogLines) log.Dequeue();
                }
            }, lowPriority, cancel);

            lock (sync)
            {
                if (cause == EngineError.BeatmapNotFound) throw new EngineException(EngineError.BeatmapNotFound);
                if (exit == 0) return;
                var details = string.Join(Environment.NewLine, errors.Count > 0 ? errors : log);
                throw new EngineException(cause ?? EngineError.Failed, details);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private IEnumerable<string> Common(string replay, string name, RenderOptions options, RenderRange? range = null) =>
    [
        "-replay=" + replay,
        "-skin=" + options.Skin,
        "-out=" + name,
        "-noupdatecheck",
        "-nodbcheck",
        "-sPatch=" + EngineSettings.Build(options, songsFolder, range)
    ];

    private static string NewName() => "job_" + Guid.NewGuid().ToString("N");

    private static string Seconds(TimeSpan time) => time.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\b(panic|fatal|error|failed|invalid)\b(?!.*osu!api)", RegexOptions.IgnoreCase)]
    private static partial Regex ErrorPattern();

    [GeneratedRegex(@"Progress:\s*(\d{1,3})%")]
    private static partial Regex ProgressPattern();
}
