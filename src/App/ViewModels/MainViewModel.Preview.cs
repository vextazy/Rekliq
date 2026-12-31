using Avalonia;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.Input;
using Rekliq.Core;
using Rekliq.Core.Engine;

namespace Rekliq.App.ViewModels;

public sealed partial class MainViewModel
{
    [RelayCommand(CanExecute = nameof(CanPlay))]
    private void Play()
    {
        if (IsPlaying) StopClip();
        else if (Selected is { Beatmap: not null } item) clipTask = PlayClipAsync(item);
    }

    private bool CanPlay() => Selected?.Beatmap is not null && !IsRendering;

    private void RangeChanged()
    {
        OnPropertyChanged(nameof(RangeStart));
        OnPropertyChanged(nameof(RangeEnd));
        OnPropertyChanged(nameof(PreviewTotal));
    }

    private async Task PlayClipAsync(ReplayItem item)
    {
        previewCancel?.Cancel();
        using var cancel = new CancellationTokenSource();
        clipCancel = cancel;
        IsPlaying = true;
        var last = item.RangeEnd ?? PreviewLength;
        var start = PreviewTime < RangeStart || PreviewTime > last - MinRange ? RangeStart : PreviewTime;
        var speed = item.Speed;
        var options = PreviewOptions() with { Fps = ClipFps };
        var end = start + ClipLength.TotalSeconds * speed;
        if (item.RangeEnd is not null || item.EndsEarly) end = Math.Min(end, last);
        var range = item.CreateRange(start, end);
        still = Preview;
        try
        {
            await games.PrepareSkinAsync(ChosenSkin, cancel.Token);
            var file = await PrepareClipAsync(item, range, options, cancel.Token);
            PreviewStatus = "";
            var frameSize = new PixelSize(options.Width, options.Height);
            await clips.PlayAsync(file, frameSize, ClipFps, range.LeadIn(ClipFps), range.Length, (frame, time) =>
            {
                Preview = frame;
                MoveClock(Math.Min(PreviewLength, start + time.TotalSeconds * speed));
            }, cancel.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e) when (Problems.IsRenderError(e))
        {
            errors.Remember("Clip", e, item.Replay.Player);
            Status = T.PreviewFailed;
        }
        finally
        {
            if (clipCancel == cancel) clipCancel = null;
            Preview = still;
            still = null;
            IsPlaying = false;
            PreviewStatus = IsRendering ? T.PreviewPaused : "";
            if (Selected == item) MoveClock(item.PreviewSeconds);
            if (stillOutdated) RequestPreview();
        }
    }

    private async Task<string> PrepareClipAsync(ReplayItem item, RenderRange range, RenderOptions options, CancellationToken cancel)
    {
        var key = (item.Replay.FilePath, range, options);
        if (clipKey == key && clipFile is not null && File.Exists(clipFile)) return clipFile;

        DeleteClip();
        var file = Path.Combine(AppInfo.ClipFolder, Guid.NewGuid().ToString("N") + ".mp4");
        PreviewStatus = T.PreparingClip;
        var report = new Progress<int>(percent =>
        {
            if (cancel.IsCancellationRequested || !PreviewStatus.StartsWith(T.PreparingClip)) return;
            PreviewStatus = $"{T.PreparingClip} {percent}%";
        });
        await engine.RenderClipAsync(item.Replay.FilePath, file, range, options, report, cancel);
        clipFile = file;
        clipKey = key;
        return file;
    }

    public void StopClip() => clipCancel?.Cancel();

    private void MoveClock(double seconds)
    {
        movingClock = true;
        PreviewTime = seconds;
        movingClock = false;
    }

    private void DeleteClip()
    {
        clipKey = null;
        clipFile = null;
        FileCleanup.TryDeleteFolder(AppInfo.ClipFolder);
    }

    private void ShowSelected()
    {
        PlayCommand.NotifyCanExecuteChanged();
        var seconds = Selected?.PreviewSeconds ?? 0;
        PreviewLength = Math.Max(1, Selected?.PlaySeconds ?? 1);
        OnPropertyChanged(nameof(PreviewStart));
        MoveClock(seconds);
        OnPropertyChanged(nameof(PreviewClock));
        RangeChanged();
        ReplacePreview(null);
        RequestPreview();
    }

    private async void RequestPreview()
    {
        previewCancel?.Cancel();
        stillOutdated = true;
        if (IsPlaying)
        {
            StopClip();
            return;
        }

        if (!ready || IsRendering) return;
        if (Selected is not { Beatmap: not null } item || !engine.IsAvailable)
        {
            PreviewStatus = "";
            return;
        }

        using var cancel = new CancellationTokenSource();
        previewCancel = cancel;
        try
        {
            await Task.Delay(PreviewDelay, cancel.Token);
            PreviewStatus = T.LoadingPreview;
            await games.PrepareSkinAsync(ChosenSkin, cancel.Token);
            var time = TimeSpan.FromSeconds(PreviewTime);
            var image = await engine.CaptureFrameAsync(item.Replay.FilePath, time, PreviewOptions(), cancel.Token);
            cancel.Token.ThrowIfCancellationRequested();
            using var stream = new MemoryStream(image);
            ReplacePreview(new Bitmap(stream));
            stillOutdated = false;
            PreviewStatus = "";
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e) when (Problems.IsRenderError(e) || e is ArgumentException)
        {
            errors.Remember("Preview", e, item.Replay.Player);
            PreviewStatus = T.PreviewFailed;
        }
        finally
        {
            if (previewCancel == cancel) previewCancel = null;
        }
    }

    private void ReplacePreview(Bitmap? image)
    {
        if (IsPlaying)
        {
            still?.Dispose();
            still = image;
            return;
        }

        var old = Preview;
        Preview = image;
        old?.Dispose();
    }

    private RenderOptions PreviewOptions()
    {
        var options = CurrentOptions();
        var scale = (double)PreviewLongSide / Math.Max(options.Width, options.Height);
        return options with
        {
            Width = Even(options.Width * scale),
            Height = Even(options.Height * scale),
            Quality = VideoQuality.Recommended
        };
    }

    private static int Even(double value) => (int)Math.Round(value / 2) * 2;

    partial void OnPreviewTimeChanged(double value)
    {
        if (movingClock || Selected is null || Math.Abs(Selected.PreviewSeconds - value) < 0.01) return;
        Selected.PreviewSeconds = value;
        RequestPreview();
    }

    partial void OnMusicVolumeChanged(int value) => StopClip();
    partial void OnHitsoundVolumeChanged(int value) => StopClip();
}
