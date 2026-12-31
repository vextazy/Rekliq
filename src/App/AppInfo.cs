namespace Rekliq.App;

public static class AppInfo
{
    public const string Name = "Rekliq";
    public const string FolderName = "Rekliq";
    public const string Author = "vextazy";
    public const string DiscordUrl = "https://discord.gg/sDmQwDGDfn";

    public const string DownloadUrl = "https://github.com/vextazy/Rekliq/releases/latest";
    public const string LatestVersionUrl = "https://api.github.com/repos/vextazy/Rekliq/releases/latest";

    public const string EngineUrl = "https://github.com/Wieku/danser-go/releases/download/0.11.0/danser-0.11.0-win.zip";
    public const string EngineChecksum = "749b2e66e36c3e2217910923802f08de9bc1c0858fcb6ffae861a6787fb21eee";

    public static Version Number { get; } = typeof(AppInfo).Assembly.GetName().Version ?? new Version(1, 0);
    public static string Version { get; } = Text(Number);

    public static string Text(Version version) => version.ToString(version.Build > 0 ? 3 : 2);

    public static string LicensesFile { get; } = Path.Combine(AppContext.BaseDirectory, "Licenses.txt");

    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), FolderName);

    public static string CrashFile { get; } = Path.Combine(DataFolder, "crash.txt");

    public static string ClipFolder { get; } = Path.Combine(DataFolder, "Clips");

    public static string EngineFolder { get; } = Path.Combine(DataFolder, "Engine", "danser-0.11.0");

    public static string DefaultOutputFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), Name);
}
