using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Rekliq.App.Localization;
using Rekliq.App.Services;
using Rekliq.Core;
using Rekliq.Core.Engine;
using Rekliq.Core.Osu;

namespace Rekliq.App.ViewModels;

public enum Page
{
    Queue,
    Done,
    Settings
}

public sealed partial class MainViewModel : ObservableObject
{
    private const double DefaultPreviewPosition = 0.4;
    private const int PreviewLongSide = 960;
    private const int ClipFps = 60;
    private const int KeptVideos = 50;
    private const double MinRange = 1;
    private const double RangeEdge = 0.05;
    private static readonly TimeSpan MessageTime = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ClipLength = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan PreviewDelay = TimeSpan.FromMilliseconds(450);

    private readonly SettingsStore store;
    private readonly ReplayEngine engine;
    private readonly IDialogs dialogs;
    private readonly MapDownloader downloader;
    private readonly ClipPlayer clips;
    private readonly SemaphoreSlim downloads = new(1, 1);
    private readonly string? savedOsuFolder;
    private readonly string? savedLazerFolder;
    private readonly string dataFolder;
    private readonly string savedSkin;
    private readonly UpdateChecker updates;
    private readonly EngineInstaller engineInstaller;
    private readonly ErrorReport errors;
    private readonly QueueStore savedQueue;
    private GameLibrary games;
    private string? hardwareEncoder;
    private CancellationTokenSource? previewCancel;
    private CancellationTokenSource? renderCancel;
    private Task renderTask = Task.CompletedTask;
    private CancellationTokenSource? clipCancel;
    private Task clipTask = Task.CompletedTask;
    private (string Replay, RenderRange Range, RenderOptions Options)? clipKey;
    private string? clipFile;
    private Bitmap? still;
    private bool stillOutdated;
    private bool movingClock;
    private bool ready;
    private bool queueLoaded;
    private bool queueSafe;
    private bool changingLists;
    private bool movingItem;

    public MainViewModel(SettingsStore store, ReplayEngine engine, IDialogs dialogs, string dataFolder)
    {
        this.dataFolder = dataFolder;
        games = new GameLibrary(null, null, dataFolder);
        this.store = store;
        this.engine = engine;
        this.dialogs = dialogs;
        savedQueue = new QueueStore(Path.Combine(dataFolder, "queue.json"));
        errors = new ErrorReport { Crash = new CrashLog(Path.Combine(dataFolder, Path.GetFileName(AppInfo.CrashFile))).Take() };
        hasCrash = errors.Crash is not null;
        clips = new ClipPlayer(engine.FfmpegPath);

        var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"{AppInfo.Name}/{AppInfo.Version}");
        downloader = new MapDownloader(http);
        updates = new UpdateChecker(http, AppInfo.LatestVersionUrl);
        engineInstaller = new EngineInstaller(http, AppInfo.EngineUrl, AppInfo.EngineChecksum, AppInfo.EngineFolder);

        var saved = store.Load();
        savedOsuFolder = saved.OsuFolder;
        savedLazerFolder = saved.LazerFolder;
        savedSkin = saved.Skin;
        language = Languages.FirstOrDefault(x => x.Value == saved.Language) ?? Languages[0];
        t = Texts.For(language.Value);
        outputFolder = saved.OutputFolder;
        downloadMaps = saved.DownloadMaps;
        lowPriority = saved.LowPriority;
        checkUpdates = saved.CheckUpdates;
        backgroundDim = saved.BackgroundDim;
        showPp = saved.ShowPp;
        showKeys = saved.ShowKeys;
        musicVolume = saved.MusicVolume;
        hitsoundVolume = saved.HitsoundVolume;
        qualities = CreateQualities();
        interfaces = CreateInterfaces();
        interfaceStyle = interfaces.FirstOrDefault(x => x.Value == saved.Interface) ?? interfaces[0];
        cursorSize = Math.Clamp(saved.CursorSize, 50, 200);
        showHits = saved.ShowHits;
        quality = qualities.FirstOrDefault(x => x.Value == saved.Quality) ?? qualities[1];
        storyboard = saved.Storyboard;
        showResults = saved.ShowResults;
        openFolderWhenDone = saved.OpenFolderWhenDone;
        sizes = CreateSizes();
        size = sizes.FirstOrDefault(x => x.Value == new VideoSize(saved.Width, saved.Height)) ?? sizes[1];
        fps = FpsChoices.Contains(saved.Fps) ? saved.Fps : 60;
        encoders = CreateEncoders();
        encoder = encoders.First(x => x.Value == saved.UseGraphicsCard);
        skins = [new Choice<SkinRef>(SkinRef.Default, T.DefaultSkin)];
        skin = skins[0];
        status = T.QueueEmpty;
    }

    public event Action<string, string>? QueueFinished;

    public ObservableCollection<ReplayItem> Queue { get; } = [];
    public ObservableCollection<ReplayItem> Finished { get; } = [];
    public IReadOnlyList<int> FpsChoices { get; } = [30, 60, 120];
    public IReadOnlyList<Choice<string>> Languages { get; } = [new("en", "English"), new("pl", "Polski")];
    public string AppName => AppInfo.Name;
    public string AppVersion => $"{AppInfo.Name} {AppInfo.Version}";
    public string AuthorText => $"{T.Author}: {AppInfo.Author}";
    public bool HasDiscord => AppInfo.DiscordUrl.Length > 0;

    [ObservableProperty] private Texts t;
    [ObservableProperty] private Choice<string> language;
    [ObservableProperty] private string outputFolder;
    [ObservableProperty] private bool downloadMaps;
    [ObservableProperty] private bool lowPriority;
    [ObservableProperty] private int backgroundDim;
    [ObservableProperty] private bool showPp;
    [ObservableProperty] private bool showKeys;
    [ObservableProperty] private int musicVolume;
    [ObservableProperty] private int hitsoundVolume;
    [ObservableProperty] private IReadOnlyList<Choice<VideoQuality>> qualities;
    [ObservableProperty] private Choice<VideoQuality>? quality;
    [ObservableProperty] private IReadOnlyList<Choice<InterfaceStyle>> interfaces;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasInterface))] private Choice<InterfaceStyle>? interfaceStyle;
    [ObservableProperty] private int cursorSize;
    [ObservableProperty] private bool checkUpdates;
    [ObservableProperty] private bool hasCrash;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasUpdate), nameof(UpdateText))] private Version? newVersion;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(TrayText), nameof(ProgressText))] private TimeSpan? timeLeft;
    [ObservableProperty] private bool showHits;
    [ObservableProperty] private bool storyboard;
    [ObservableProperty] private bool showResults;
    [ObservableProperty] private bool openFolderWhenDone;
    [ObservableProperty] private IReadOnlyList<Choice<VideoSize>> sizes;
    [ObservableProperty] private Choice<VideoSize>? size;
    [ObservableProperty] private int fps;
    [ObservableProperty] private IReadOnlyList<Choice<bool>> encoders;
    [ObservableProperty] private Choice<bool>? encoder;
    [ObservableProperty] private IReadOnlyList<Choice<SkinRef>> skins;
    [ObservableProperty] private Choice<SkinRef>? skin;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TrayText))]
    private string status;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TrayText), nameof(ProgressText))]
    private int progress;

    [ObservableProperty] private Bitmap? preview;
    [ObservableProperty] private string previewStatus = "";
    [ObservableProperty] private double previewLength = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayText))]
    private bool isPlaying;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewClock))]
    private double previewTime;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsQueue), nameof(IsDone), nameof(IsSettings), nameof(IsWork))]
    [NotifyPropertyChangedFor(nameof(Items), nameof(ListTitle), nameof(ShowNoVideos), nameof(HasProblem))]
    private Page page;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection), nameof(PreviewTotal))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand), nameof(PlayCommand))]
    private ReplayItem? selected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RenderText), nameof(CanEdit), nameof(IsWorking))]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand), nameof(PlayCommand))]
    [NotifyCanExecuteChangedFor(nameof(ChangeOsuFolderCommand), nameof(ChangeLazerFolderCommand))]
    private bool isRendering;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWorking), nameof(RenderText))]
    [NotifyCanExecuteChangedFor(nameof(ToggleRenderCommand))]
    private bool isInstalling;

    public bool IsQueue => Page == Page.Queue;
    public bool IsDone => Page == Page.Done;
    public bool IsSettings => Page == Page.Settings;
    public bool IsWork => !IsSettings;
    public bool HasSelection => Selected is not null;
    public bool CanEdit => !IsRendering;
    public bool IsWorking => IsRendering || IsInstalling;
    private bool CanToggleRender => !IsInstalling;
    public bool ShowNoVideos => IsDone && Finished.Count == 0;
    public string ListTitle => IsDone ? T.Videos : T.Replays;
    public string TrayText
    {
        get
        {
            if (!IsRendering) return $"{AppInfo.Name}\n{Status}";
            var waiting = Queue.Count(x => x.CanRender);
            return $"{ProgressText}  {Status}" + (waiting > 0 ? $"\n{T.Remaining}: {waiting}" : "");
        }
    }

    public string PlayText => IsPlaying ? T.Stop : T.Play;
    public string RenderText => IsRendering ? T.Stop : IsInstalling || engine.IsAvailable ? T.Render : T.TryAgain;
    public string PreviewClock => ReplayItem.Clock(TimeSpan.FromSeconds(Math.Max(0, PreviewTime - PreviewStart) / (Selected?.Speed ?? 1)));
    public string PreviewTotal => ReplayItem.Clock(Selected?.VideoLength ?? TimeSpan.Zero);
    public double PreviewStart => Math.Min(Selected?.FirstMoment ?? 0, PreviewLength - MinRange);

    public double RangeStart
    {
        get => Selected?.RangeStart ?? PreviewStart;
        set
        {
            if (Selected is not { Beatmap: not null } item) return;
            var start = Math.Min(value, (item.RangeEnd ?? item.PlaySeconds) - MinRange);
            item.RangeStart = start > item.FirstMoment + RangeEdge ? start : null;
            RangeChanged();
        }
    }

    public double RangeEnd
    {
        get => Selected?.RangeEnd ?? PreviewLength;
        set
        {
            if (Selected is not { Beatmap: not null } item) return;
            var end = Math.Max(value, (item.RangeStart ?? item.FirstMoment) + MinRange);
            item.RangeEnd = end < item.PlaySeconds - RangeEdge ? end : null;
            RangeChanged();
        }
    }

    public bool HasUpdate => NewVersion is not null;
    public string UpdateText => NewVersion is { } version ? string.Format(T.NewVersion, AppInfo.Text(version)) : "";
    public bool HasProblem => IsQueue && Selected is { Problem: not ItemProblem.None };
    public bool CanTryAgain => Selected?.State switch
    {
        ItemState.MapMissing => true,
        ItemState.Failed => !IsRendering && Selected.Problem is not (ItemProblem.ReplayGone or ItemProblem.ReplayDamaged),
        _ => false
    };
    public string ProblemText => Selected?.Problem switch
    {
        ItemProblem.MapNotOnline => T.MapNotOnline,
        ItemProblem.MapNotDownloaded => T.MapNotDownloaded,
        ItemProblem.DownloadsOff => T.DownloadsOff,
        ItemProblem.WrongMode => T.OtherMode,
        ItemProblem.ReplayGone => T.ReplayGone,
        ItemProblem.ReplayDamaged => T.ReplayDamaged,
        ItemProblem.DiskFull => T.DiskFull,
        ItemProblem.CannotSave => T.CannotSave,
        ItemProblem.GraphicsCard => T.GraphicsCardFailed,
        ItemProblem.Unknown => T.UnknownProblem,
        _ => ""
    };

    public string ProgressText => TimeLeft is { } left ? $"{Progress}%, {T.Left(left)}" : $"{Progress}%";
    public bool HasInterface => InterfaceStyle?.Value != Rekliq.Core.Engine.InterfaceStyle.Hidden;
    public string OsuFolderText => games.Stable?.Root ?? T.NotFound;
    public string LazerFolderText => games.Lazer?.Root ?? T.NotFound;
    public string QueueCount => Queue.Count > 0 ? Queue.Count.ToString() : "";
    public string FinishedCount => Finished.Count > 0 ? Finished.Count.ToString() : "";
    public ObservableCollection<ReplayItem> Items => IsDone ? Finished : Queue;

    public async Task StartAsync(IReadOnlyList<string> files)
    {
        engine.ForgetMaps();
        GameLibrary.ClearWork(dataFolder);
        await UseGamesAsync(OsuInstallation.Detect(savedOsuFolder), LazerInstallation.Detect(savedLazerFolder), savedSkin);
        ready = true;
        var preparing = PrepareEngineAsync();
        UpdateStatus();
        var checking = FindUpdateAsync();
        var restoring = await LoadQueueAsync();
        var adding = AddFilesAsync(files);
        await restoring;
        queueSafe = true;
        await Task.WhenAll(preparing, adding, checking);
        SaveQueue();
    }

    private async Task FindUpdateAsync()
    {
        if (CheckUpdates) NewVersion = await updates.FindNewerAsync(AppInfo.Number);
    }

    private async Task TellAsync(string message)
    {
        Status = message;
        if (!IsRendering) return;
        await Task.Delay(MessageTime);
        if (Status == message && Queue.FirstOrDefault(x => x.State == ItemState.Rendering) is { } item) Status = RenderingText(item);
    }

    public async Task ShutdownAsync()
    {
        SaveSettings();
        SaveQueue();
        previewCancel?.Cancel();
        renderCancel?.Cancel();
        StopClip();
        await Task.WhenAll(renderTask, clipTask);
        DeleteClip();
        GameLibrary.ClearWork(dataFolder);
    }

    [RelayCommand]
    private void ShowPage(Page target) => Page = target;

    [RelayCommand]
    private void OpenVideo()
    {
        if (Selected?.VideoPath is { } path && File.Exists(path)) Shell.Open(path);
    }

    [RelayCommand]
    private void ShowInFolder()
    {
        if (Selected?.VideoPath is { } path) Shell.ShowInFolder(path);
    }

    [RelayCommand]
    private void OpenDiscord() => Shell.Open(AppInfo.DiscordUrl);

    [RelayCommand]
    private void DownloadUpdate() => Shell.Open(AppInfo.DownloadUrl);

    [RelayCommand]
    private async Task CopyCrashAsync()
    {
        await CopyReportAsync();
        HasCrash = false;
    }

    [RelayCommand]
    private async Task CopyReportAsync()
    {
        var options = CurrentOptions();
        var text = await Task.Run(() => errors.Create(options, hardwareEncoder));
        await TellAsync(await dialogs.CopyAsync(text) ? T.ReportCopied : T.CopyFailed);
    }

    [RelayCommand]
    private void OpenLicenses() => Shell.Open(AppInfo.LicensesFile);

    private void UpdateStatus()
    {
        if (IsRendering) return;
        OnPropertyChanged(nameof(RenderText));
        Status = IsInstalling ? Progress < 100 ? T.EngineLoading : T.EngineInstalling
            : !engine.IsAvailable ? T.EngineNotDownloaded
            : Queue.Any(x => x.CanRender) ? T.Ready
            : Queue.Count > 0 ? ""
            : Finished.Count > 0 ? T.AllDone
            : T.QueueEmpty;
    }

    partial void OnPageChanged(Page value)
    {
        StopClip();
        // The list clears its selection when its items change, so select after that.
        Dispatcher.UIThread.Post(SelectVisible);
    }

    private void SelectVisible()
    {
        if (!IsSettings && (Selected is null || !Items.Contains(Selected))) Selected = Items.FirstOrDefault();
    }

    partial void OnSelectedChanged(ReplayItem? oldValue, ReplayItem? newValue)
    {
        if (oldValue is not null) oldValue.PropertyChanged -= OnSelectedItemChanged;
        if (newValue is not null) newValue.PropertyChanged += OnSelectedItemChanged;
        ProblemChanged();
    }

    private void OnSelectedItemChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ReplayItem.Problem) or nameof(ReplayItem.State)) ProblemChanged();
    }

    private void ProblemChanged()
    {
        OnPropertyChanged(nameof(HasProblem));
        OnPropertyChanged(nameof(CanTryAgain));
        OnPropertyChanged(nameof(ProblemText));
    }

    partial void OnSelectedChanged(ReplayItem? value)
    {
        if (!movingItem) ShowSelected();
    }
}
