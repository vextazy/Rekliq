namespace Rekliq.Core;

public static class DiskSpace
{
    private const long LowBytes = 100L * 1024 * 1024;
    private const int HandleDiskFull = unchecked((int)0x80070027);
    private const int DiskFull = unchecked((int)0x80070070);

    public static bool IsFull(Exception error) => error is IOException && error.HResult is HandleDiskFull or DiskFull;

    public static bool IsLow(string path)
    {
        try
        {
            var root = Path.GetPathRoot(Path.GetFullPath(path));
            return !string.IsNullOrEmpty(root) && new DriveInfo(root).AvailableFreeSpace < LowBytes;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }
}
