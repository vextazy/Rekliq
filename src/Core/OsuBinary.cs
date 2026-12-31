using System.Text;

namespace Rekliq.Core;

internal static class OsuBinary
{
    private const int MaxStringLength = 16 * 1024 * 1024;

    public static string ReadOsuString(this BinaryReader reader)
    {
        var marker = reader.ReadByte();
        if (marker == 0) return string.Empty;
        if (marker != 0x0b) throw new InvalidDataException("Unexpected string marker.");

        var length = reader.Read7BitEncodedInt();
        if (length is < 0 or > MaxStringLength) throw new InvalidDataException("Invalid string length.");

        var bytes = reader.ReadBytes(length);
        if (bytes.Length != length) throw new EndOfStreamException();
        return Encoding.UTF8.GetString(bytes);
    }

    public static void SkipOsuString(this BinaryReader reader)
    {
        var marker = reader.ReadByte();
        if (marker == 0) return;
        if (marker != 0x0b) throw new InvalidDataException("Unexpected string marker.");
        reader.Skip(reader.Read7BitEncodedInt());
    }

    public static void Skip(this BinaryReader reader, long bytes)
    {
        if (bytes < 0 || reader.BaseStream.Position + bytes > reader.BaseStream.Length)
            throw new EndOfStreamException();
        reader.BaseStream.Seek(bytes, SeekOrigin.Current);
    }
}
