using System.Runtime.InteropServices;

namespace Rekliq.Core.Osu;

public static class GameFiles
{
    public static void Gather(IEnumerable<GameFile> files, string target)
    {
        var staging = Path.GetFullPath(target) + ".partial";
        if (Directory.Exists(staging)) Directory.Delete(staging, true);
        Directory.CreateDirectory(staging);
        foreach (var file in files)
        {
            var path = Path.GetFullPath(Path.Combine(staging, file.Name));
            if (!path.StartsWith(staging + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
            if (!File.Exists(file.Path) || File.Exists(path)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (!OperatingSystem.IsWindows() || !CreateHardLink(path, file.Path, 0)) File.Copy(file.Path, path);
        }

        if (Directory.Exists(target)) Directory.Delete(target, true);
        Directory.Move(staging, target);
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateHardLinkW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLink(string link, string existing, nint security);
}
