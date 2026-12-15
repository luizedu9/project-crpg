using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Crpg.Core.Tests;

/// <summary>A decoded image: <see cref="Pixels"/> holds one RGBA value per pixel (0xRRGGBBAA), row by row.</summary>
public sealed record PngImage(int Width, int Height, uint[] Pixels);

/// <summary>
/// Minimal PNG reader for the palette check (no image library in the tests): every colour type and bit depth,
/// non-interlaced only. <see cref="WriteRgba"/> writes the 8-bit RGBA images the tests need.
/// </summary>
public static class Png
{
    private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];

    /// <summary>Decodes <paramref name="data"/>; throws <see cref="InvalidDataException"/> on a file it cannot read.</summary>
    public static PngImage Read(byte[] data)
    {
        if (data.Length < 8 || !data.AsSpan(0, 8).SequenceEqual(Signature))
        {
            throw new InvalidDataException("not a PNG file");
        }

        int width = 0, height = 0, bitDepth = 0, colorType = 0, interlace = 0;
        byte[] palette = [];
        byte[] transparency = [];
        using var idat = new MemoryStream();
        for (var pos = 8; pos + 8 <= data.Length;)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(pos));
            var type = Encoding.ASCII.GetString(data, pos + 4, 4);
            var chunk = data.AsSpan(pos + 8, length);
            switch (type)
            {
                case "IHDR":
                    width = BinaryPrimitives.ReadInt32BigEndian(chunk);
                    height = BinaryPrimitives.ReadInt32BigEndian(chunk[4..]);
                    bitDepth = chunk[8];
                    colorType = chunk[9];
                    interlace = chunk[12];
                    break;
                case "PLTE":
                    palette = chunk.ToArray();
                    break;
                case "tRNS":
                    transparency = chunk.ToArray();
                    break;
                case "IDAT":
                    idat.Write(chunk);
                    break;
            }

            pos += 12 + length;
        }

        if (interlace != 0)
        {
            throw new InvalidDataException("interlaced PNG is not supported; save it without interlacing");
        }

        var channels = colorType switch
        {
            0 or 3 => 1,
            2 => 3,
            4 => 2,
            6 => 4,
            _ => throw new InvalidDataException($"unknown colour type {colorType}"),
        };
        var bitsPerPixel = channels * bitDepth;
        var stride = ((width * bitsPerPixel) + 7) / 8;
        var filterBytes = Math.Max(1, bitsPerPixel / 8);

        idat.Position = 0;
        using var zlib = new ZLibStream(idat, CompressionMode.Decompress);
        using var raw = new MemoryStream();
        zlib.CopyTo(raw);
        var bytes = raw.ToArray();

        var pixels = new uint[width * height];
        var previous = new byte[stride];
        var row = new byte[stride];
        for (var y = 0; y < height; y++)
        {
            var offset = y * (stride + 1);
            Unfilter(bytes[offset], bytes.AsSpan(offset + 1, stride), row, previous, filterBytes);
            for (var x = 0; x < width; x++)
            {
                pixels[(y * width) + x] = Pixel(row, x, channels, bitDepth, colorType, palette, transparency);
            }

            (previous, row) = (row, previous);
        }

        return new PngImage(width, height, pixels);
    }

    /// <summary>Encodes an 8-bit RGBA image (0xRRGGBBAA per pixel).</summary>
    public static byte[] WriteRgba(int width, int height, uint[] pixels)
    {
        using var raw = new MemoryStream();
        for (var y = 0; y < height; y++)
        {
            raw.WriteByte(0);
            for (var x = 0; x < width; x++)
            {
                var p = pixels[(y * width) + x];
                raw.Write([(byte)(p >> 24), (byte)(p >> 16), (byte)(p >> 8), (byte)p]);
            }
        }

        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            raw.Position = 0;
            raw.CopyTo(zlib);
        }

        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8;
        header[9] = 6;

        using var file = new MemoryStream();
        file.Write(Signature);
        WriteChunk(file, "IHDR", header);
        WriteChunk(file, "IDAT", compressed.ToArray());
        WriteChunk(file, "IEND", []);
        return file.ToArray();
    }

    private static void Unfilter(byte filter, ReadOnlySpan<byte> source, byte[] row, byte[] previous, int bpp)
    {
        for (var i = 0; i < row.Length; i++)
        {
            int left = i >= bpp ? row[i - bpp] : 0;
            int up = previous[i];
            int upLeft = i >= bpp ? previous[i - bpp] : 0;
            var predictor = filter switch
            {
                0 => 0,
                1 => left,
                2 => up,
                3 => (left + up) / 2,
                4 => Paeth(left, up, upLeft),
                _ => throw new InvalidDataException($"unknown filter {filter}"),
            };
            row[i] = (byte)(source[i] + predictor);
        }
    }

    private static int Paeth(int a, int b, int c)
    {
        var p = a + b - c;
        int pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    private static uint Pixel(byte[] row, int x, int channels, int depth, int colorType, byte[] palette, byte[] trns)
    {
        int Sample(int channel)
        {
            var index = (x * channels) + channel;
            return depth switch
            {
                8 => row[index],
                16 => row[index * 2],
                _ => (row[index * depth / 8] >> (8 - depth - (index * depth % 8))) & ((1 << depth) - 1),
            };
        }

        int Scale(int v) => depth < 8 ? v * 255 / ((1 << depth) - 1) : v;

        switch (colorType)
        {
            case 3:
                var i = Sample(0);
                var alpha = i < trns.Length ? trns[i] : 255;
                return Rgba(palette[i * 3], palette[(i * 3) + 1], palette[(i * 3) + 2], alpha);
            case 0:
                var grey = Scale(Sample(0));
                return Rgba(grey, grey, grey, trns.Length >= 2 && Sample(0) == ReadKey(trns, 0, depth) ? 0 : 255);
            case 4:
                return Rgba(Sample(0), Sample(0), Sample(0), Sample(1));
            case 2:
                var keyed = trns.Length >= 6 && Sample(0) == ReadKey(trns, 0, depth)
                    && Sample(1) == ReadKey(trns, 1, depth) && Sample(2) == ReadKey(trns, 2, depth);
                return Rgba(Sample(0), Sample(1), Sample(2), keyed ? 0 : 255);
            default:
                return Rgba(Sample(0), Sample(1), Sample(2), Sample(3));
        }
    }

    // A tRNS key is 16-bit per channel; compare it at the sample's own depth (high byte for 16-bit).
    private static int ReadKey(byte[] trns, int channel, int depth) =>
        depth == 16 ? trns[channel * 2] : BinaryPrimitives.ReadUInt16BigEndian(trns.AsSpan(channel * 2));

    private static uint Rgba(int r, int g, int b, int a) => ((uint)r << 24) | ((uint)g << 16) | ((uint)b << 8) | (uint)a;

    private static void WriteChunk(Stream stream, string type, byte[] data)
    {
        var typeBytes = Encoding.ASCII.GetBytes(type);
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        stream.Write(length);
        stream.Write(typeBytes);
        stream.Write(data);
        var crc = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32([.. typeBytes, .. data]));
        stream.Write(crc);
    }

    private static uint Crc32(byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in data)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++)
            {
                crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
            }
        }

        return ~crc;
    }
}
