using System.Buffers.Binary;
using System.IO.Compression;

namespace Elnaz.Web.Data;

/// <summary>
/// Generates valid, lightweight PNG watch-dial placeholder images in pure C#
/// without any OS-specific graphics dependencies.
/// </summary>
public static class PlaceholderImageGenerator
{
    public static byte[] CreateWatchPng(int variantIndex, int size = 240)
    {
        // Elnaz palette variants: ivory, charcoal, rose-gold, champagne, pearl, midnight
        var palettes = new (byte BgR, byte BgG, byte BgB, byte DialR, byte DialG, byte DialB, byte AccentR, byte AccentG, byte AccentB)[]
        {
            (250, 247, 242, 255, 255, 255, 183, 110, 121), // Ivory + White + Rose Gold
            (245, 239, 230, 31, 36, 33, 183, 110, 121),    // Warm Ivory + Charcoal + Rose Gold
            (31, 36, 33, 250, 247, 242, 212, 165, 165),    // Charcoal + Ivory + Soft Rose
            (246, 237, 235, 252, 249, 245, 166, 94, 106),  // Blush + Pearl + Deep Rose
            (238, 235, 228, 45, 52, 54, 196, 154, 108),    // Stone + Slate + Champagne Gold
            (250, 247, 242, 242, 230, 225, 120, 74, 82)    // Ivory + Rose Mist + Burgundy Rose
        };

        var p = palettes[Math.Abs(variantIndex) % palettes.Length];
        int stride = 1 + size * 3;
        byte[] raw = new byte[size * stride];

        double cx = size / 2.0;
        double cy = size / 2.0;
        double outerBezel = size * 0.34;
        double innerBezel = size * 0.30;
        double strapHalfW = size * 0.12;

        for (int y = 0; y < size; y++)
        {
            int rowStart = y * stride;
            raw[rowStart] = 0; // PNG filter type 0 (None)

            for (int x = 0; x < size; x++)
            {
                double dx = x - cx;
                double dy = y - cy;
                double dist = Math.Sqrt(dx * dx + dy * dy);

                byte r = p.BgR, g = p.BgG, b = p.BgB;

                // Watch strap (top & bottom)
                if (Math.Abs(dx) <= strapHalfW && dist >= innerBezel)
                {
                    r = p.AccentR;
                    g = p.AccentG;
                    b = p.AccentB;
                }

                // Bezel ring
                if (dist <= outerBezel && dist >= innerBezel)
                {
                    r = p.AccentR;
                    g = p.AccentG;
                    b = p.AccentB;
                }
                // Watch dial face
                else if (dist < innerBezel)
                {
                    r = p.DialR;
                    g = p.DialG;
                    b = p.DialB;

                    // Simple clock hands (10:10 aesthetic)
                    bool isCenterDot = dist < size * 0.025;
                    bool isMinuteHand = dx > 0 && dx < size * 0.19 && Math.Abs(dy + dx * 0.45) < 2.2;
                    bool isHourHand = dx < 0 && dx > -size * 0.13 && Math.Abs(dy + (-dx) * 0.6) < 2.5;
                    bool isHourMarker = dist > innerBezel - size * 0.045 && dist < innerBezel - size * 0.015 &&
                                        (Math.Abs(dx) < 2.0 || Math.Abs(dy) < 2.0);

                    if (isCenterDot || isMinuteHand || isHourHand || isHourMarker)
                    {
                        r = p.AccentR;
                        g = p.AccentG;
                        b = p.AccentB;
                    }
                }

                int idx = rowStart + 1 + x * 3;
                raw[idx] = r;
                raw[idx + 1] = g;
                raw[idx + 2] = b;
            }
        }

        using var ms = new MemoryStream();
        // PNG signature
        ms.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

        // IHDR
        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr[0..4], size);
        BinaryPrimitives.WriteInt32BigEndian(ihdr[4..8], size);
        ihdr[8] = 8; // bit depth
        ihdr[9] = 2; // RGB
        ihdr[10] = 0;
        ihdr[11] = 0;
        ihdr[12] = 0;
        WriteChunk(ms, "IHDR", ihdr);

        // IDAT
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            zlib.Write(raw, 0, raw.Length);
        }
        WriteChunk(ms, "IDAT", compressed.ToArray());

        // IEND
        WriteChunk(ms, "IEND", ReadOnlySpan<byte>.Empty);
        return ms.ToArray();
    }

    private static void WriteChunk(Stream stream, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> lenBytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(lenBytes, data.Length);
        stream.Write(lenBytes);

        byte[] typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
        stream.Write(typeBytes);
        stream.Write(data);

        uint crc = Crc32(typeBytes, data);
        Span<byte> crcBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc);
        stream.Write(crcBytes);
    }

    private static uint Crc32(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFF;
        foreach (byte b in type) crc = UpdateCrc(crc, b);
        foreach (byte b in data) crc = UpdateCrc(crc, b);
        return crc ^ 0xFFFFFFFF;
    }

    private static uint UpdateCrc(uint crc, byte b)
    {
        crc ^= b;
        for (int i = 0; i < 8; i++)
            crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
        return crc;
    }
}
