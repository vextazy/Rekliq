using System.ComponentModel;
using System.Diagnostics;

namespace Rekliq.App.Services;

public static class Shell
{
    public static void Open(string target)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
        }
    }

    public static void ShowInFolder(string file)
    {
        if (File.Exists(file))
        {
            using var process = Process.Start("explorer.exe", $"/select,\"{file}\"");
        }
        else if (Path.GetDirectoryName(file) is { } folder && Directory.Exists(folder))
        {
            Open(folder);
        }
    }
}
