using System.Text;
using System.Text.Json;
using SharpCompress.Common;

namespace Rekliq.Core.Replays;

public static class ReplayReader
{
    private const int LazerDetailsVersion = 30000001;

    public static Replay Read(string path)
    {
        using var stream = File.OpenRead(path);
        return Read(stream, path);
    }

    public static Replay Read(Stream stream, string path)
    {
        using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        try
        {
            var mode = reader.ReadByte();
            if (mode > 3) throw new InvalidDataException("Not a replay file.");

            var version = reader.ReadInt32();
            var beatmapHash = reader.ReadOsuString().ToLowerInvariant();
            var player = reader.ReadOsuString();
            reader.ReadOsuString();

            int great = reader.ReadUInt16();
            int ok = reader.ReadUInt16();
            int meh = reader.ReadUInt16();
            reader.ReadUInt16();
            reader.ReadUInt16();
            int misses = reader.ReadUInt16();
            reader.ReadInt32();
            int maxCombo = reader.ReadUInt16();
            reader.ReadByte();
            var mods = (Mods)reader.ReadUInt32();
            reader.ReadOsuString();
            var ticks = reader.ReadInt64();

            if (!IsHash(beatmapHash)) throw new InvalidDataException("Replay has no beatmap hash.");

            var end = Optional(() => ReplayData.ReadEnd(ReplayData.ReadBlock(reader)));
            var lazer = version >= LazerDetailsVersion ? Optional(() => ReadLazerScore(reader)) : null;
            return new Replay(
                path, mode, beatmapHash, player,
                lazer?.Accuracy ?? Accuracy(great, ok, meh, misses),
                maxCombo, misses,
                lazer?.Mods ?? PlayMods.From(mods),
                ToDate(ticks), end);
        }
        catch (EndOfStreamException e)
        {
            throw new InvalidDataException("The replay file is incomplete.", e);
        }
    }

    public static double Accuracy(int great, int ok, int meh, int misses)
    {
        var total = great + ok + meh + misses;
        return total == 0 ? 0 : (great * 300.0 + ok * 100.0 + meh * 50.0) / (total * 300.0);
    }

    private static LazerScore ReadLazerScore(BinaryReader reader)
    {
        reader.Skip(sizeof(long));
        return LazerScore.Parse(ReplayData.ReadBlock(reader));
    }

    private static T? Optional<T>(Func<T?> read)
    {
        try
        {
            return read();
        }
        catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException
            or FormatException or JsonException or SharpCompressException)
        {
            return default;
        }
    }

    private static bool IsHash(string value) => value.Length == 32 && value.All(char.IsAsciiHexDigit);

    private static DateTime ToDate(long ticks) =>
        ticks > 0 && ticks <= DateTime.MaxValue.Ticks ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.UnixEpoch;
}
