using CommunityToolkit.Mvvm.Input;
using Rekliq.App.Localization;
using Rekliq.App.Services;
using Rekliq.Core.Engine;
using Rekliq.Core.Osu;
using Style = Rekliq.Core.Engine.InterfaceStyle;

namespace Rekliq.App.ViewModels;

public sealed partial class MainViewModel
{
    [RelayCommand]
    private void OpenOutputFolder()
    {
        if (Problems.CanSaveTo(OutputFolder) || Directory.Exists(OutputFolder)) Shell.Open(OutputFolder);
        else Status = T.CannotSave;
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task ChangeOsuFolderAsync()
    {
        if (await dialogs.PickFolderAsync(T.OsuFolder, games.Stable?.Root) is not { } folder) return;
        if (OsuInstallation.IsValid(folder)) await ChangeGamesAsync(new OsuInstallation(folder), games.Lazer?.Root);
        else Status = T.InvalidOsuFolder;
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task ChangeLazerFolderAsync()
    {
        if (await dialogs.PickFolderAsync(T.LazerFolder, games.Lazer?.Root) is not { } folder) return;
        if (LazerInstallation.IsValid(folder)) await ChangeGamesAsync(games.Stable, folder);
        else Status = T.InvalidLazerFolder;
    }

    private async Task ChangeGamesAsync(OsuInstallation? stable, string? lazer)
    {
        await UseGamesAsync(stable, lazer, Skin?.Value.Id);
        SaveSettings();
        UpdateStatus();
        await Task.WhenAll(Queue.Where(x => x.State == ItemState.MapMissing).ToList().Select(x => FindMapAsync(x)));
    }

    [RelayCommand]
    private async Task ChangeOutputFolderAsync()
    {
        if (await dialogs.PickFolderAsync(T.OutputFolder, OutputFolder) is not { } folder) return;
        OutputFolder = folder;
        SaveSettings();
    }

    private RenderOptions CurrentOptions()
    {
        var chosen = Size?.Value ?? new VideoSize(1920, 1080);
        return new RenderOptions
        {
            Width = chosen.Width,
            Height = chosen.Height,
            Fps = Fps,
            Encoder = Encoder?.Value != false && hardwareEncoder is not null ? hardwareEncoder : Core.Engine.Encoders.Software,
            BackgroundDim = BackgroundDim,
            Skin = games.SkinFolderName(ChosenSkin),
            SkinsFolder = games.SkinsFolder(ChosenSkin),
            ShowPp = ShowPp,
            ShowKeys = ShowKeys,
            ShowHits = ShowHits,
            CursorSize = CursorSize,
            Interface = InterfaceStyle?.Value ?? Style.Full,
            MusicVolume = MusicVolume,
            HitsoundVolume = HitsoundVolume,
            Quality = Quality?.Value ?? VideoQuality.Recommended,
            Storyboard = Storyboard,
            ShowResults = ShowResults
        };
    }

    private SkinRef ChosenSkin => Skin?.Value ?? SkinRef.Default;

    private async Task UseGamesAsync(OsuInstallation? stable, string? lazer, string? preferredSkin)
    {
        var installed = lazer is null ? null : new LazerInstallation(lazer, Path.Combine(dataFolder, "Work", "lazer.realm"));
        var library = new GameLibrary(stable, installed, dataFolder);
        var found = await Task.Run(library.FindSkins);
        games = library;
        Skins = [new Choice<SkinRef>(SkinRef.Default, T.DefaultSkin), .. found.Select(x => new Choice<SkinRef>(x, SkinLabel(x)))];
        Skin = Skins.FirstOrDefault(x => x.Value.Id == preferredSkin) ?? Skins[0];
        OnPropertyChanged(nameof(OsuFolderText));
        OnPropertyChanged(nameof(LazerFolderText));
    }

    private string SkinLabel(SkinRef skin)
    {
        var name = skin.Name.Trim(' ', '-');
        return skin.Source == SkinSource.Lazer && games.Stable is not null ? $"{name} (lazer)" : name;
    }

    private IReadOnlyList<Choice<VideoSize>> CreateSizes() =>
    [
        new(new(1280, 720), "1280 × 720"),
        new(new(1920, 1080), "1920 × 1080"),
        new(new(2560, 1440), "2560 × 1440"),
        new(new(3840, 2160), "3840 × 2160"),
        new(new(1080, 1920), $"1080 × 1920, {T.Vertical}")
    ];

    private IReadOnlyList<Choice<InterfaceStyle>> CreateInterfaces() =>
    [
        new(Style.Full, T.FullInterface),
        new(Style.Minimal, T.MinimalInterface),
        new(Style.Hidden, T.NoInterface)
    ];

    private IReadOnlyList<Choice<VideoQuality>> CreateQualities() =>
    [
        new(VideoQuality.SmallerFile, T.SmallerFile),
        new(VideoQuality.Recommended, T.Recommended),
        new(VideoQuality.Best, T.Best)
    ];

    private IReadOnlyList<Choice<bool>> CreateEncoders() => [new(true, T.GraphicsCard), new(false, T.Processor)];

    private void SaveSettings()
    {
        var chosen = Size?.Value ?? new VideoSize(1920, 1080);
        store.Save(new AppSettings
        {
            Language = Language.Value,
            OsuFolder = games.Stable?.Root ?? savedOsuFolder,
            LazerFolder = games.Lazer?.Root ?? savedLazerFolder,
            OutputFolder = OutputFolder,
            DownloadMaps = DownloadMaps,
            LowPriority = LowPriority,
            CheckUpdates = CheckUpdates,
            Width = chosen.Width,
            Height = chosen.Height,
            Fps = Fps,
            UseGraphicsCard = Encoder?.Value ?? true,
            BackgroundDim = BackgroundDim,
            Skin = ChosenSkin.Id,
            ShowPp = ShowPp,
            ShowKeys = ShowKeys,
            ShowHits = ShowHits,
            CursorSize = CursorSize,
            Interface = InterfaceStyle?.Value ?? Style.Full,
            MusicVolume = MusicVolume,
            HitsoundVolume = HitsoundVolume,
            Quality = Quality?.Value ?? VideoQuality.Recommended,
            Storyboard = Storyboard,
            ShowResults = ShowResults,
            OpenFolderWhenDone = OpenFolderWhenDone
        });
    }

    partial void OnLanguageChanged(Choice<string> value)
    {
        changingLists = true;
        var chosenSize = Size?.Value;
        var chosenEncoder = Encoder?.Value;
        var chosenQuality = Quality?.Value;
        var chosenInterface = InterfaceStyle?.Value;
        var chosenSkin = Skin?.Value;
        T = Texts.For(value.Value);
        Sizes = CreateSizes();
        Size = Sizes.FirstOrDefault(x => x.Value == chosenSize) ?? Sizes[1];
        Qualities = CreateQualities();
        Quality = Qualities.FirstOrDefault(x => x.Value == chosenQuality) ?? Qualities[1];
        Interfaces = CreateInterfaces();
        InterfaceStyle = Interfaces.FirstOrDefault(x => x.Value == chosenInterface) ?? Interfaces[0];
        Encoders = CreateEncoders();
        Encoder = Encoders.FirstOrDefault(x => x.Value == chosenEncoder) ?? Encoders[0];
        Skins = [new Choice<SkinRef>(SkinRef.Default, T.DefaultSkin), .. Skins.Skip(1)];
        Skin = Skins.FirstOrDefault(x => x.Value == chosenSkin) ?? Skins[0];
        foreach (var item in Queue.Concat(Finished)) item.Texts = T;
        ProblemChanged();
        OnPropertyChanged(nameof(UpdateText));
        changingLists = false;
        PreviewStatus = "";
        OnPropertyChanged(nameof(ListTitle));
        OnPropertyChanged(nameof(RenderText));
        OnPropertyChanged(nameof(PlayText));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(AuthorText));
        OnPropertyChanged(nameof(OsuFolderText));
        OnPropertyChanged(nameof(LazerFolderText));
        UpdateStatus();
        SaveSettings();
    }

    partial void OnSizeChanged(Choice<VideoSize>? value) => OptionChanged();
    partial void OnSkinChanged(Choice<SkinRef>? value) => OptionChanged();
    partial void OnBackgroundDimChanged(int value) => OptionChanged();
    partial void OnShowPpChanged(bool value) => OptionChanged();
    partial void OnShowKeysChanged(bool value) => OptionChanged();
    partial void OnShowHitsChanged(bool value) => OptionChanged();
    partial void OnCursorSizeChanged(int value) => OptionChanged();
    partial void OnInterfaceStyleChanged(Choice<InterfaceStyle>? value) => OptionChanged();
    partial void OnStoryboardChanged(bool value) => OptionChanged();

    private void OptionChanged()
    {
        if (!changingLists) RequestPreview();
    }
}
