using System.Globalization;
using System.Text;
using SharpCompress.Compressors.LZMA;

namespace Rekliq.Core.Replays;

internal static class ReplayData
{
    private const int PropertiesLength = 5;
    private const int HeaderLength = 13;
    private const int MaxLength = 128 * 1024 * 1024;
    // The last frame holds the random seed instead of a cursor position.
    private const string SeedFrame = "-12345";

    public static byte[] ReadBlock(BinaryReader reader)
    {
        var length = reader.ReadInt32();
        if (length is < 0 or > MaxLength) throw new InvalidDataException("Invalid block length.");
        var data = reader.ReadBytes(length);
        return data.Length == length ? data : throw new EndOfStreamException();
    }

    public static TimeSpan? ReadEnd(byte[] compressed)
    {
        if (compressed.Length == 0) return null;
        var text = Encoding.ASCII.GetString(Decompress(compressed)).AsSpan();
        var total = 0.0;
        while (text.Length > 0)
        {
            var comma = text.IndexOf(',');
            var frame = comma < 0 ? text : text[..comma];
            text = comma < 0 ? [] : text[(comma + 1)..];
            var bar = frame.IndexOf('|');
            if (bar < 0 || frame[..bar].SequenceEqual(SeedFrame)) continue;
            if (double.TryParse(frame[..bar], NumberStyles.Float, CultureInfo.InvariantCulture, out var delta)) total += delta;
        }

        return total > 0 && total < TimeSpan.FromDays(1).TotalMilliseconds ? TimeSpan.FromMilliseconds(total) : null;
    }

    public static byte[] Decompress(byte[] data)
    {
        if (data.Length < HeaderLength) throw new InvalidDataException("The replay data is incomplete.");
        var length = BitConverter.ToInt64(data, PropertiesLength);
        if (length is < -1 or > MaxLength) throw new InvalidDataException("The replay data is too large.");
        using var input = new MemoryStream(data, HeaderLength, data.Length - HeaderLength);
        using var lzma = new LzmaStream(data[..PropertiesLength], input, data.Length - HeaderLength, length);
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        while (lzma.Read(buffer, 0, buffer.Length) is var read and > 0)
        {
            if (output.Length + read > MaxLength) throw new InvalidDataException("The replay data is too large.");
            output.Write(buffer, 0, read);
        }

        return output.ToArray();
    }
}
