using System.IO.Compression;
using System.Security.Cryptography;

namespace Rekliq.Core.Osu;

public static class MapArchive
{
    public const string Extension = ".osz";
    public const long MaxBytes = 500L * 1024 * 1024;
    private const long MaxUnpackedBytes = 2L * 1024 * 1024 * 1024;

    public static void Unpack(string archive, string target)
    {
        using var zip = ZipFile.OpenRead(archive);
        if (zip.Entries.Sum(x => x.Length) > MaxUnpackedBytes) throw new InvalidDataException("The beatmap archive is too large.");
        zip.ExtractToDirectory(target);
    }

    public static void Import(string archive, string mapsFolder, string stagingFolder)
    {
        if (new FileInfo(archive).Length > MaxBytes) throw new InvalidDataException("The beatmap archive is too large.");
        using var stream = File.OpenRead(archive);
        var target = Path.Combine(mapsFolder, Convert.ToHexString(SHA256.HashData(stream))[..32].ToLowerInvariant());
        if (Directory.Exists(target)) return;

        var staging = Path.Combine(stagingFolder, Guid.NewGuid().ToString("N"));
        try
        {
            Unpack(archive, staging);
            if (!Directory.EnumerateFiles(staging, "*.osu", SearchOption.AllDirectories).Any())
                throw new InvalidDataException("The archive has no beatmaps.");
            Directory.CreateDirectory(mapsFolder);
            Directory.Move(staging, target);
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }
    }
}
