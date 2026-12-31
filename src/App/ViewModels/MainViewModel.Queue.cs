using CommunityToolkit.Mvvm.Input;
using Rekliq.App.Services;
using Rekliq.Core;
using Rekliq.Core.Osu;
using Rekliq.Core.Replays;

namespace Rekliq.App.ViewModels;

public sealed partial class MainViewModel
{
    private async Task<Task> LoadQueueAsync()
    {
        var (waiting, finished) = await Task.Run(() =>
        {
            var saved = savedQueue.Load();
            return (saved.Waiting.Select(Restore).OfType<ReplayItem>().ToList(),
                saved.Finished.Where(x => File.Exists(x.Video)).Select(Restore).OfType<ReplayItem>().ToList());
        });
        foreach (var item in waiting.Where(x => !IsInQueue(x.Replay.FilePath))) Queue.Add(item);
        foreach (var item in finished) Finished.Add(item);
        queueLoaded = true;
        // If a replay from the list crashes the program, the next start begins with an empty queue.
        savedQueue.Delete();
        Selected ??= Queue.FirstOrDefault();
        CountsChanged();
        return Task.WhenAll([
            .. waiting.Where(x => x.State != ItemState.WrongMode).Select(x => FindMapAsync(x)),
            .. finished.Select(FindTitleAsync)
        ]);
    }

    private ReplayItem? Restore(SavedReplay saved)
    {
        try
        {
            var item = CreateItem(saved.File);
            item.RangeStart = saved.Start;
            item.RangeEnd = saved.End;
            if (saved.Video is null) return item;
            item.VideoPath = saved.Video;
            item.VideoBytes = new FileInfo(saved.Video).Length;
            item.State = ItemState.Done;
            return item;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private async Task FindTitleAsync(ReplayItem item)
    {
        try
        {
            if (await games.FindAsync(item.Replay.BeatmapHash) is not { } map) return;
            item.Timing = map.Timing;
            item.Beatmap = map.Beatmap;
            item.PreviewSeconds = item.FirstMoment + (item.PlaySeconds - item.FirstMoment) * DefaultPreviewPosition;
            if (Selected == item) ShowSelected();
        }
        catch (Exception e) when (Problems.IsExpected(e))
        {
        }
    }

    private void SaveQueue()
    {
        if (!queueLoaded) return;
        savedQueue.Save(new SavedQueue
        {
            Waiting = Queue.Select(Save).ToList(),
            Finished = Finished.Take(KeptVideos).Select(Save).ToList()
        });
    }

    private static SavedReplay Save(ReplayItem item) =>
        new(item.Replay.FilePath, item.RangeStart, item.RangeEnd, item.State == ItemState.Done ? item.VideoPath : null);

    private bool IsInQueue(string file) => Queue.Any(x => x.Replay.FilePath.Equals(file, StringComparison.OrdinalIgnoreCase));

    private ReplayItem CreateItem(string file)
    {
        var item = new ReplayItem(ReplayReader.Read(file), T);
        if (item.Replay.IsStandard) return item;
        item.State = ItemState.WrongMode;
        item.Problem = ItemProblem.WrongMode;
        return item;
    }

    public async Task AddFilesAsync(IEnumerable<string> files)
    {
        var message = "";
        var maps = new List<string>();
        var replays = new List<string>();
        foreach (var file in files)
        {
            var extension = Path.GetExtension(file);
            if (extension.Equals(".osr", StringComparison.OrdinalIgnoreCase)) replays.Add(file);
            else if (extension.Equals(MapArchive.Extension, StringComparison.OrdinalIgnoreCase)) maps.Add(file);
            else message = T.UnknownFile;
        }

        var (imported, mapMessage) = await ImportMapsAsync(maps);
        if (mapMessage.Length > 0) message = mapMessage;

        var added = new List<ReplayItem>();
        foreach (var file in replays)
        {
            if (IsInQueue(file)) continue;
            try
            {
                var item = await Task.Run(() => CreateItem(file));
                Queue.Add(item);
                added.Add(item);
            }
            catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                message = T.InvalidReplay;
            }
        }

        if (added.Count > 0)
        {
            Page = Page.Queue;
            Selected = added[0];
        }

        CountsChanged();
        var missing = imported ? Queue.Where(x => x.State == ItemState.MapMissing).ToList() : [];
        await Task.WhenAll([
            .. added.Where(x => x.State != ItemState.WrongMode).Select(x => FindMapAsync(x)),
            .. missing.Select(x => FindMapAsync(x, false))
        ]);

        if (imported && message.Length == 0)
        {
            var matched = missing.Concat(added).Any(x => x.State == ItemState.Ready);
            message = !matched && missing.Count > 0 ? T.MapNotNeeded : Queue.Count > 0 ? T.MapAdded : T.MapAddedAlone;
        }

        if (message.Length > 0) await TellAsync(message);
    }

    private async Task<(bool Imported, string Message)> ImportMapsAsync(IReadOnlyList<string> archives)
    {
        var imported = false;
        var message = "";
        foreach (var archive in archives)
        {
            try
            {
                await games.ImportAsync(archive);
                imported = true;
            }
            catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                message = DiskSpace.IsFull(e) ? T.DiskFull : T.InvalidMap;
            }
        }

        return (imported, message);
    }

    [RelayCommand]
    private async Task AddAsync() => await AddFilesAsync(await dialogs.PickReplaysAsync(T.Add, games.ReplaysFolder));

    [RelayCommand(CanExecute = nameof(CanRemove))]
    private void Remove()
    {
        if (Selected is not { } item) return;
        var list = Items;
        var index = list.IndexOf(item);
        list.Remove(item);
        Selected = list.Count > 0 ? list[Math.Clamp(index, 0, list.Count - 1)] : null;
        CountsChanged();
    }

    public bool MoveInQueue(ReplayItem item, int target)
    {
        var index = Queue.IndexOf(item);
        if (!IsQueue || index < 0 || item.State == ItemState.Rendering) return false;
        var rendering = Queue.FirstOrDefault(x => x.State == ItemState.Rendering);
        if (rendering is not null && index > Queue.IndexOf(rendering)) target = Math.Max(target, Queue.IndexOf(rendering) + 1);
        if (target == index || target < 0 || target >= Queue.Count) return false;

        var kept = Selected;
        movingItem = true;
        Queue.Move(index, target);
        Selected = kept;
        movingItem = false;
        return true;
    }

    private bool CanRemove() => Selected is not null && !IsRendering;

    private void MoveToFinished(ReplayItem item)
    {
        var wasSelected = Selected == item;
        Queue.Remove(item);
        Finished.Insert(0, item);
        if (wasSelected && IsQueue) Selected = Queue.FirstOrDefault();
        CountsChanged();
    }

    private async Task FindMapAsync(ReplayItem item, bool download = true)
    {
        var maps = games;
        var problem = download ? DownloadMaps ? ItemProblem.MapNotOnline : ItemProblem.DownloadsOff : item.Problem;
        item.Problem = ItemProblem.None;
        try
        {
            item.State = ItemState.FindingMap;
            var hash = item.Replay.BeatmapHash;
            var map = await maps.FindAsync(hash);
            if (map is null && download && DownloadMaps)
            {
                item.State = ItemState.DownloadingMap;
                await downloads.WaitAsync();
                try
                {
                    map = await maps.FindAsync(hash);
                    if (map is null && await downloader.DownloadAsync(hash, maps.DownloadFolder)) map = await maps.FindAsync(hash);
                }
                finally
                {
                    downloads.Release();
                }
            }

            if (map is not null) item.Timing = map.Timing;
            item.Beatmap = map?.Beatmap;
            item.State = map is null ? ItemState.MapMissing : ItemState.Ready;
            if (map is null) item.Problem = problem;
            item.PreviewSeconds = item.FirstMoment + (item.PlaySeconds - item.FirstMoment) * DefaultPreviewPosition;
        }
        catch (Exception e) when (Problems.IsExpected(e))
        {
            item.State = ItemState.MapMissing;
            errors.Remember("Map", e, item.Replay.Player);
            item.Problem = Problems.OfDownload(e, maps.DownloadFolder);
        }

        UpdateStatus();
        if (Selected == item) ShowSelected();
    }

    private void CountsChanged()
    {
        OnPropertyChanged(nameof(QueueCount));
        OnPropertyChanged(nameof(FinishedCount));
        OnPropertyChanged(nameof(ShowNoVideos));
        if (queueSafe) SaveQueue();
        if (!IsRendering) UpdateStatus();
    }
}
