namespace Rekliq.App.Localization;

public sealed partial record Texts
{
    public static Texts English { get; } = new();

    public string Queue { get; init; } = "Queue";
    public string Done { get; init; } = "Finished";
    public string Settings { get; init; } = "Settings";
    public string Replays { get; init; } = "Replays";
    public string Videos { get; init; } = "Finished videos";
    public string Add { get; init; } = "Add .osr";
    public string Remove { get; init; } = "Remove from list";
    public string DropHere { get; init; } = "Drop .osr files here";
    public string DropTitle { get; init; } = "Drop a replay here";
    public string ChooseFile { get; init; } = "Choose a file";
    public string NoVideos { get; init; } = "Finished videos will show up here";
    public string Picture { get; init; } = "Picture";
    public string Resolution { get; init; } = "Resolution";
    public string Vertical { get; init; } = "vertical";
    public string Encoding { get; init; } = "Encoding";
    public string GraphicsCard { get; init; } = "Graphics card";
    public string Processor { get; init; } = "Processor";
    public string BackgroundDim { get; init; } = "Background dim";
    public string Skin { get; init; } = "Skin";
    public string DefaultSkin { get; init; } = "Default";
    public string PpCounter { get; init; } = "PP counter";
    public string Keys { get; init; } = "Key overlay";
    public string Hitsounds { get; init; } = "Hitsounds";
    public string Storyboard { get; init; } = "Storyboard and background video";
    public string Play { get; init; } = "Play";
    public string PreparingClip { get; init; } = "Preparing clip";
    public string OpenVideo { get; init; } = "Open video";
    public string ShowInFolder { get; init; } = "Show in folder";
    public string LoadingPreview { get; init; } = "Loading preview";
    public string PreviewFailed { get; init; } = "Preview is not available";
    public string PreviewPaused { get; init; } = "Preview returns after rendering";
    public string Language { get; init; } = "Language";
    public string DownloadMaps { get; init; } = "Download missing maps";
    public string LowPriority { get; init; } = "Keep the computer responsive";
    public string OsuFolder { get; init; } = "osu! folder";
    public string OutputFolder { get; init; } = "Video folder";
    public string Change { get; init; } = "Change";
    public string NotFound { get; init; } = "Not found";
    public string Render { get; init; } = "Render queue";
    public string Stop { get; init; } = "Stop";
    public string Ready { get; init; } = "Ready to render";
    public string QueueEmpty { get; init; } = "Add a replay to start";
    public string AllDone { get; init; } = "All videos are ready";
    public string Rendering { get; init; } = "Rendering";
    public string Waiting { get; init; } = "Waiting";
    public string FindingMap { get; init; } = "Finding map";
    public string DownloadingMap { get; init; } = "Downloading map";
    public string MapMissing { get; init; } = "Map missing";
    public string Failed { get; init; } = "Failed";
    public string WrongMode { get; init; } = "osu! mode only";
    public string InvalidReplay { get; init; } = "This replay could not be read";
    public string InvalidOsuFolder { get; init; } = "This folder does not contain osu!.exe";
    public string EngineLoading { get; init; } = "First start: downloading the danser engine";
    public string EngineInstalling { get; init; } = "Unpacking the engine";
    public string EngineNotDownloaded { get; init; } = "The engine could not be downloaded. Check your internet connection and try again";
    public string RenderFailed { get; init; } = "Rendering failed";
    public string Position { get; init; } = "Preview position";

    public string Open { get; init; } = "Open";
    public string Quit { get; init; } = "Quit";
    public string StopAndQuit { get; init; } = "Stop and quit";
    public string Remaining { get; init; } = "In queue";

    public string OpenFolderWhenDone { get; init; } = "Open the video folder when the queue finishes";
    public string ResultsScreen { get; init; } = "Results screen at the end of the video";

    public string VideosReady { get; init; } = "Your videos are ready";
    public string VideoReady { get; init; } = "Your video is ready";
    public string ReadyCount { get; init; } = "Ready";
    public string FailedCount { get; init; } = "Failed";

    public string About { get; init; } = "About";
    public string Author { get; init; } = "Author";
    public string Licenses { get; init; } = "Licenses";

    public string Quality { get; init; } = "Quality";
    public string SmallerFile { get; init; } = "Smaller file";
    public string Recommended { get; init; } = "Recommended";
    public string Best { get; init; } = "Best";
    public string Sound { get; init; } = "Sound";
    public string Music { get; init; } = "Music";

    public string CursorSize { get; init; } = "Cursor size";
    public string InterfaceStyle { get; init; } = "Interface";
    public string FullInterface { get; init; } = "Full interface";
    public string MinimalInterface { get; init; } = "Minimal interface";
    public string NoInterface { get; init; } = "No interface";
    public string Hits { get; init; } = "Hit counter";

    public string MapNotOnline { get; init; } = "This version of the map is not available online. If you have its .osz file, drop it here.";
    public string MapNotDownloaded { get; init; } = "The map could not be downloaded. Check your internet connection and try again, or drop its .osz file here.";
    public string DownloadsOff { get; init; } = "The map is missing and downloading is turned off in Settings. Turn it on or drop the .osz file here.";
    public string OtherMode { get; init; } = "This replay is from another game mode. Only the standard osu! mode is supported.";
    public string ReplayGone { get; init; } = "The .osr file was deleted or moved. Add it again.";
    public string ReplayDamaged { get; init; } = "This .osr file is damaged. Download or save it again.";
    public string DiskFull { get; init; } = "There is not enough disk space. Free up some space and try again.";
    public string CannotSave { get; init; } = "Videos cannot be saved in the chosen folder. Pick another one in Settings and try again.";
    public string GraphicsCardFailed { get; init; } = "The graphics card could not write the video. Change encoding to Processor in Settings and try again.";
    public string UnknownProblem { get; init; } = "Something went wrong while rendering. Try again.";
    public string TryAgain { get; init; } = "Try again";
    public string MapAdded { get; init; } = "Map added";
    public string MapAddedAlone { get; init; } = "Map added. Now add an .osr replay";
    public string MapNotNeeded { get; init; } = "Map added, but it is not the missing one";
    public string InvalidMap { get; init; } = "This map could not be read";
    public string UnknownFile { get; init; } = "This file is not a replay (.osr) or a map (.osz)";

    public string CopyReport { get; init; } = "Copy error details";
    public string ReportCopied { get; init; } = "Copied. Paste it on Discord";
    public string CopyCrash { get; init; } = "Rekliq crashed: copy details";
    public string CopyFailed { get; init; } = "Copying failed";
    public string CheckUpdates { get; init; } = "Check for new versions";
    public string NewVersion { get; init; } = "Download version {0}";

    public string TimeLeft { get; init; } = "{0} left";

    public string LazerFolder { get; init; } = "osu!lazer folder";
    public string InvalidLazerFolder { get; init; } = "This folder has no osu!lazer data (client.realm)";

    public string Left(TimeSpan time)
    {
        var seconds = Math.Max(5, (int)Math.Ceiling(time.TotalSeconds / 5) * 5);
        var minutes = (int)Math.Ceiling(time.TotalMinutes);
        var text = seconds < 60 ? $"{seconds} s" : minutes < 60 ? $"{minutes} min" : $"{minutes / 60} h {minutes % 60} min";
        return string.Format(TimeLeft, text);
    }

    public static Texts For(string language) => language == "pl" ? Polish : English;
}
