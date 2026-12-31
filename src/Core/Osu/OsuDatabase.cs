using System.Text;

namespace Rekliq.Core.Osu;

public static class OsuDatabase
{
    // Star ratings are stored as floats instead of doubles since this version.
    private const int CompactRatingsVersion = 20250107;
    private const int NoEntrySizeVersion = 20191106;
    private const int FloatStatsVersion = 20140609;

    public static Dictionary<string, Beatmap> Read(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var memory = new MemoryStream();
        file.CopyTo(memory);
        memory.Position = 0;
        return Read(memory);
    }

    public static Dictionary<string, Beatmap> Read(Stream stream)
    {
        using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        var version = reader.ReadInt32();
        if (version < FloatStatsVersion) throw new InvalidDataException("This osu! database is too old.");

        reader.Skip(4 + 1 + 8);
        reader.SkipOsuString();

        var count = reader.ReadInt32();
        if (count < 0) throw new InvalidDataException("Invalid beatmap count.");

        var maps = new Dictionary<string, Beatmap>();
        for (var i = 0; i < count; i++)
        {
            var map = ReadBeatmap(reader, version);
            if (map.Hash.Length == 32) maps[map.Hash] = map;
        }

        return maps;
    }

    private static Beatmap ReadBeatmap(BinaryReader reader, int version)
    {
        if (version < NoEntrySizeVersion) reader.Skip(4);

        var artist = reader.ReadOsuString();
        reader.SkipOsuString();
        var title = reader.ReadOsuString();
        reader.SkipOsuString();
        reader.SkipOsuString();
        var difficulty = reader.ReadOsuString();
        reader.SkipOsuString();
        var hash = reader.ReadOsuString().ToLowerInvariant();
        var file = reader.ReadOsuString();
        reader.Skip(1 + 3 * 2 + 8 + 4 * 4 + 8);

        var ratingSize = version >= CompactRatingsVersion ? 10 : 14;
        for (var mode = 0; mode < 4; mode++) reader.Skip((long)reader.ReadInt32() * ratingSize);

        reader.Skip(4);
        var length = TimeSpan.FromMilliseconds(reader.ReadInt32());
        reader.Skip(4);
        reader.Skip((long)reader.ReadInt32() * 17);
        reader.Skip(3 * 4 + 4 + 2 + 4 + 1);
        reader.SkipOsuString();
        reader.SkipOsuString();
        reader.Skip(2);
        reader.SkipOsuString();
        reader.Skip(1 + 8 + 1);
        var folder = reader.ReadOsuString();
        reader.Skip(8 + 5 + 4 + 1);

        return new Beatmap(hash, artist, title, difficulty, length, Path.Combine(folder, file));
    }
}
