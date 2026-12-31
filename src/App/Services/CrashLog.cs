using System.Globalization;
using Rekliq.Core;

namespace Rekliq.App.Services;

public sealed class CrashLog(string path)
{
    private const int MaxLength = 1500;

    public void Watch() => AppDomain.CurrentDomain.UnhandledException += (_, e) => Save(e.ExceptionObject.ToString() ?? "unknown");

    public void Save(string error)
    {
        var clean = PrivateText.Clean(error, Environment.UserName, Environment.MachineName);
        var time = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, $"{time}, {AppInfo.Version}\n{(clean.Length > MaxLength ? clean[..MaxLength] : clean)}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    public string? Take()
    {
        try
        {
            if (!File.Exists(path)) return null;
            var text = File.ReadAllText(path);
            File.Delete(path);
            return text;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
