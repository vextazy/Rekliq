using System.Diagnostics;
using CommunityToolkit.Mvvm.Input;
using Rekliq.App.Services;
using Rekliq.Core;
using Rekliq.Core.Engine;
using Rekliq.Core.Osu;

namespace Rekliq.App.ViewModels;

public sealed partial class MainViewModel
{
    private async Task PrepareEngineAsync()
    {
        if (!engine.IsAvailable && !await InstallEngineAsync()) return;
        hardwareEncoder = await Task.Run(DetectEncoderAsync);
    }

    private async Task<bool> InstallEngineAsync()
    {
        string? failure = null;
        Progress = 0;
        IsInstalling = true;
        UpdateStatus();
        try
        {
            await engineInstaller.InstallAsync(new Progress<int>(percent =>
            {
                if (!IsInstalling) return;
                Progress = percent;
                UpdateStatus();
            }));
        }
        catch (Exception e) when (Problems.IsExpected(e))
        {
            errors.Remember("Engine download", e);
            failure = DiskSpace.IsFull(e) || DiskSpace.IsLow(dataFolder) ? T.DiskFull : T.EngineNotDownloaded;
        }
        finally
        {
            IsInstalling = false;
            Progress = 0;
        }

        UpdateStatus();
        if (failure is not null) Status = failure;
        else RequestPreview();
        return failure is null;
    }

    private string RenderingText(ReplayItem item) => $"{T.Rendering}: {item.Title}";

    [RelayCommand(CanExecute = nameof(CanToggleRender))]
    private void ToggleRender()
    {
        if (IsRendering)
        {
            renderCancel?.Cancel();
            return;
        }

        if (!engine.IsAvailable)
        {
            _ = PrepareEngineAsync();
            return;
        }

        var items = Queue.Where(x => x.CanRender).ToList();
        if (items.Count == 0) return;
        SaveSettings();
        renderTask = RenderAsync(items, CurrentOptions(), ChosenSkin);
    }

    [RelayCommand]
    private async Task RetryAsync()
    {
        if (Selected is not { } item) return;
        if (item.State == ItemState.MapMissing)
        {
            await FindMapAsync(item);
            return;
        }

        if (item.State != ItemState.Failed || IsRendering) return;
        SaveSettings();
        renderTask = RenderAsync([item], CurrentOptions(), ChosenSkin);
        await renderTask;
    }

    private async Task RenderAsync(IReadOnlyList<ReplayItem> items, RenderOptions options, SkinRef skinToUse)
    {
        using var cancel = new CancellationTokenSource();
        renderCancel = cancel;
        previewCancel?.Cancel();
        StopClip();
        PreviewStatus = T.PreviewPaused;
        IsRendering = true;
        var failures = 0;
        var completed = false;
        try
        {
            var waiting = items.ToHashSet();
            while (Queue.FirstOrDefault(waiting.Contains) is { } item)
            {
                waiting.Remove(item);
                if (!await RenderItemAsync(item, options, skinToUse, cancel.Token)) failures++;
            }

            completed = true;
        }
        catch (OperationCanceledException)
        {
            foreach (var item in items.Where(x => x.State == ItemState.Rendering)) item.State = ItemState.Ready;
        }
        finally
        {
            renderCancel = null;
            IsRendering = false;
            Progress = 0;
            TimeLeft = null;
            UpdateStatus();
            if (failures > 0)
            {
                Status = T.RenderFailed;
                var failed = items.FirstOrDefault(x => x.Problem != ItemProblem.None && Queue.Contains(x));
                if (IsQueue && failed is not null) Selected = failed;
            }

            RequestPreview();
        }

        if (!completed) return;
        if (OpenFolderWhenDone && failures < items.Count) Shell.Open(OutputFolder);
        QueueFinished?.Invoke(FinishedTitle(items.Count, failures), FinishedText(items, failures));
    }

    private async Task<bool> RenderItemAsync(ReplayItem item, RenderOptions options, SkinRef skinToUse, CancellationToken cancel)
    {
        item.Progress = 0;
        item.Problem = ItemProblem.None;
        item.State = ItemState.Rendering;
        Progress = 0;
        TimeLeft = null;
        Status = RenderingText(item);

        var remaining = new RemainingTime();
        var clock = Stopwatch.StartNew();
        var report = new Progress<int>(percent =>
        {
            if (item.State != ItemState.Rendering) return;
            item.Progress = percent;
            Progress = percent;
            TimeLeft = remaining.Update(percent, clock.Elapsed);
        });

        try
        {
            if (!await Task.Run(() => Problems.CanSaveTo(OutputFolder)))
            {
                Fail(item, DiskSpace.IsLow(OutputFolder) ? ItemProblem.DiskFull : ItemProblem.CannotSave);
                return false;
            }

            var target = VideoPath.Create(OutputFolder, item.VideoName);
            await games.PrepareSkinAsync(skinToUse, cancel);
            await engine.RenderAsync(item.Replay.FilePath, target, options, item.Range, LowPriority, report, cancel);
            item.VideoPath = target;
            item.VideoBytes = new FileInfo(target).Length;
            item.State = ItemState.Done;
            MoveToFinished(item);
            return true;
        }
        catch (EngineException e) when (e.Error == EngineError.BeatmapNotFound)
        {
            item.State = ItemState.MapMissing;
            item.Problem = ItemProblem.MapNotDownloaded;
            return false;
        }
        catch (Exception e) when (Problems.IsRenderError(e))
        {
            errors.Remember("Render", e, item.Replay.Player);
            Fail(item, Problems.OfRender(e, item.Replay.FilePath, AppInfo.EngineFolder, OutputFolder));
            return false;
        }
    }

    private static void Fail(ReplayItem item, ItemProblem problem)
    {
        item.State = ItemState.Failed;
        item.Problem = problem;
    }

    private string FinishedTitle(int count, int failures) =>
        failures == count ? T.RenderFailed : count - failures == 1 ? T.VideoReady : T.VideosReady;

    private string FinishedText(IReadOnlyList<ReplayItem> items, int failures)
    {
        if (items.Count == 1) return items[0].Title;
        var text = $"{T.ReadyCount}: {items.Count - failures}";
        return failures > 0 ? $"{text}, {T.FailedCount}: {failures}" : text;
    }

    private Task<string?> DetectEncoderAsync() => Core.Engine.Encoders.DetectHardwareAsync(engine.FfmpegPath);

    partial void OnIsRenderingChanged(bool value) => ProblemChanged();
}
