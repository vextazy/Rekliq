using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using NAudio;
using NAudio.Wave;

namespace Rekliq.App.Services;

public sealed class ClipPlayer(string ffmpegPath)
{
    private const float Volume = 0.6f;
    private static readonly TimeSpan AudioLatency = TimeSpan.FromMilliseconds(100);

    public async Task PlayAsync(
        string file, PixelSize size, int fps, TimeSpan skip, TimeSpan? length,
        Action<Bitmap, TimeSpan> show, CancellationToken cancel)
    {
        var frames = new[] { CreateFrame(size), CreateFrame(size) };
        try
        {
            await Task.Run(() => RunAsync(file, size, fps, skip, length, frames, show, cancel), cancel);
        }
        finally
        {
            Dispatcher.UIThread.Post(() => Array.ForEach(frames, x => x.Dispose()), DispatcherPriority.Background);
        }
    }

    private async Task RunAsync(
        string file, PixelSize size, int fps, TimeSpan skip, TimeSpan? length,
        WriteableBitmap[] frames, Action<Bitmap, TimeSpan> show, CancellationToken cancel)
    {
        using var decoder = StartDecoder(file, skip, length);
        using var kill = cancel.Register(() => Kill(decoder));
        using var audio = Audio.Open(file, skip);
        var pixels = new byte[size.Width * size.Height * 4];
        var stream = decoder.StandardOutput.BaseStream;
        Stopwatch? clock = null;

        try
        {
            for (var index = 0; ; index++)
            {
                cancel.ThrowIfCancellationRequested();
                try
                {
                    await stream.ReadExactlyAsync(pixels, cancel);
                }
                catch (EndOfStreamException)
                {
                    cancel.ThrowIfCancellationRequested();
                    return;
                }

                if (clock is null)
                {
                    audio?.Play();
                    clock = Stopwatch.StartNew();
                }

                var time = TimeSpan.FromSeconds((double)index / fps);
                var wait = time - (clock.Elapsed - (audio is null ? TimeSpan.Zero : AudioLatency));
                if (wait < TimeSpan.FromMilliseconds(-50)) continue;
                if (wait > TimeSpan.Zero) await Task.Delay(wait, cancel);

                var frame = frames[index % 2];
                Copy(pixels, frame, size);
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    if (!cancel.IsCancellationRequested) show(frame, time);
                });
            }
        }
        finally
        {
            Kill(decoder);
        }
    }

    private Process StartDecoder(string file, TimeSpan skip, TimeSpan? length)
    {
        var info = new ProcessStartInfo(ffmpegPath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true
        };
        string[] arguments =
        [
            "-v", "quiet", "-nostdin", "-ss", skip.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture),
            "-i", file,
            .. length is { } limit ? new[] { "-t", limit.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture) } : [],
            "-an", "-f", "rawvideo", "-pix_fmt", "bgra", "pipe:1"
        ];
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        return Process.Start(info) ?? throw new IOException("The video decoder did not start.");
    }

    private static WriteableBitmap CreateFrame(PixelSize size) =>
        new(size, new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);

    private static void Copy(byte[] pixels, WriteableBitmap target, PixelSize size)
    {
        using var buffer = target.Lock();
        var row = size.Width * 4;
        for (var y = 0; y < size.Height; y++) Marshal.Copy(pixels, y * row, buffer.Address + y * buffer.RowBytes, row);
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill();
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
        }
    }

    private sealed class Audio(MediaFoundationReader reader, WaveOutEvent output) : IDisposable
    {
        public static Audio? Open(string file, TimeSpan skip)
        {
            MediaFoundationReader? reader = null;
            WaveOutEvent? output = null;
            try
            {
                reader = new MediaFoundationReader(file) { CurrentTime = skip };
                output = new WaveOutEvent { DesiredLatency = (int)AudioLatency.TotalMilliseconds, Volume = Volume };
                output.Init(reader);
                return new Audio(reader, output);
            }
            catch (Exception e) when (e is MmException or COMException or InvalidOperationException or DllNotFoundException)
            {
                output?.Dispose();
                reader?.Dispose();
                return null;
            }
        }

        public void Play() => output.Play();

        public void Dispose()
        {
            output.Dispose();
            reader.Dispose();
        }
    }
}
