using System.Text;
using Rekliq.Core.Replays;

namespace Rekliq.Tests;

internal static class TestFiles
{
    public const string Hash = "ba8d26634af75a23f8c7cce58d2eb9c0";

    public static void WriteText(BinaryWriter writer, string value)
    {
        writer.Write((byte)0x0b);
        writer.Write(value);
    }

    public static MemoryStream Replay(byte mode = 0, string hash = Hash, int version = 20260412)
    {
        var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        writer.Write(mode);
        writer.Write(version);
        WriteText(writer, hash);
        WriteText(writer, "Zażółć");
        WriteText(writer, "x");
        foreach (var count in new ushort[] { 90, 8, 1, 0, 0, 1 }) writer.Write(count);
        writer.Write(123456);
        writer.Write((ushort)40000);
        writer.Write(false);
        writer.Write((uint)(Mods.Hidden | Mods.DoubleTime | Mods.Nightcore));
        writer.Write((byte)0);
        writer.Write(new DateTime(2026, 5, 10).Ticks);
        stream.Position = 0;
        return stream;
    }
}
