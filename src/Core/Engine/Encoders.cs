using System.Globalization;

namespace Rekliq.Core.Engine;

public static class Encoders
{
    public const string Software = "libx264";
    // ffmpeg forces the first frame at or after the given time, so aim slightly early to not miss it by rounding.
    private const double HalfMillisecond = 0.0005;
    private static readonly string[] Hardware = ["h264_nvenc", "h264_qsv", "h264_amf"];

    public static (string Setting, int Value) QualityOf(string encoder, VideoQuality quality) => encoder switch
    {
        "h264_nvenc" => ("CQ", Pick(quality, 28, 22, 17)),
        "h264_qsv" => ("Quality", Pick(quality, 25, 19, 15)),
        "h264_amf" => ("CQ", Pick(quality, 26, 21, 17)),
        _ => ("CRF", Pick(quality, 23, 18, 14))
    };

    private static int Pick(VideoQuality quality, int smaller, int recommended, int best) => quality switch
    {
        VideoQuality.SmallerFile => smaller,
        VideoQuality.Best => best,
        _ => recommended
    };

    public static string KeyFrameAt(string encoder, TimeSpan time)
    {
        var force = "-force_key_frames " + (time.TotalSeconds - HalfMillisecond).ToString("0.######", CultureInfo.InvariantCulture);
        return encoder switch
        {
            "h264_nvenc" or Software => force + " -forced-idr 1",
            "h264_qsv" => force + " -forced_idr 1",
            _ => force
        };
    }

    public static async Task<string?> DetectHardwareAsync(string ffmpegPath, CancellationToken cancel = default)
    {
        if (!File.Exists(ffmpegPath)) return null;
        foreach (var encoder in Hardware)
        {
            string[] arguments =
            [
                "-hide_banner", "-loglevel", "error", "-f", "lavfi", "-i", "color=black:s=640x360:r=30",
                "-frames:v", "5", "-pix_fmt", "yuv420p", "-c:v", encoder, "-f", "null", "-"
            ];
            var info = ProcessRunner.Hidden(ffmpegPath, Path.GetDirectoryName(ffmpegPath)!, arguments);
            if (await ProcessRunner.RunAsync(info, _ => { }, false, cancel) == 0) return encoder;
        }

        return null;
    }
}
