namespace HGC.AOC._2026._09;

readonly record struct Colour(byte R, byte G, byte B);

/// <summary>
/// Writes a looping animated GIF with a fixed palette. Each frame only stores the area that changed since the
/// previous one, with any unchanged pixels inside that area left transparent.
/// </summary>
sealed class GifWriter : IDisposable
{
    const int MaxCodes = 4096;
    const byte Trailer = 0x3B;

    readonly Stream output;
    readonly Dictionary<Colour, byte> palette;
    readonly byte transparent;
    readonly int bitsPerPixel;

    Colour[,]? previous;

    // The latest frame is held back until the next one is added, so that its delay can still be extended
    byte[]? pendingImage;
    int pendingDelay;

    public GifWriter(Stream output, int width, int height, IEnumerable<Colour> colours)
    {
        this.output = output;
        var distinct = colours.Distinct().ToList();
        if (distinct.Count > 255)
        {
            throw new ArgumentException("At most 255 colours are supported", nameof(colours));
        }

        palette = distinct.Select((c, i) => (c, i)).ToDictionary(p => p.c, p => (byte)p.i);
        transparent = (byte)distinct.Count;
        bitsPerPixel = 2; // The minimum that GIF's compression allows
        while (1 << bitsPerPixel <= transparent)
        {
            ++bitsPerPixel;
        }

        output.Write("GIF89a"u8);
        WriteShort(output, width);
        WriteShort(output, height);
        // Flags (global palette of 2^bitsPerPixel colours), background colour, aspect ratio
        output.Write([(byte)(0b1111_0000 | (bitsPerPixel - 1)), 0, 0]);
        for (var i = 0; i < 1 << bitsPerPixel; ++i)
        {
            var colour = i < distinct.Count ? distinct[i] : default;
            output.Write([colour.R, colour.G, colour.B]);
        }

        // Loop forever
        output.Write([0x21, 0xFF, 11]);
        output.Write("NETSCAPE2.0"u8);
        output.Write([3, 1, 0, 0, 0]);
    }

    /// <param name="canvas">Pixels, indexed by x then y</param>
    /// <param name="delay">Time to show the frame for, in 1/100s</param>
    public void AddFrame(Colour[,] canvas, int delay)
    {
        WritePendingFrame();
        pendingImage = EncodeImage(canvas);
        pendingDelay = delay;
        previous = (Colour[,])canvas.Clone();
    }

    public void ExtendLastFrame(int delay)
    {
        pendingDelay += delay;
    }

    public void Dispose()
    {
        WritePendingFrame();
        output.WriteByte(Trailer);
    }

    void WritePendingFrame()
    {
        if (pendingImage == null)
        {
            return;
        }

        // Flags: leave the frame in place for the next to draw over, and use the transparent colour
        output.Write([0x21, 0xF9, 4, 0b0000_0101]);
        WriteShort(output, Math.Min(pendingDelay, ushort.MaxValue));
        output.Write([transparent, 0]);
        output.Write(pendingImage);
        pendingImage = null;
    }

    byte[] EncodeImage(Colour[,] canvas)
    {
        var (left, top, width, height) = GetChangedArea(canvas);

        var pixels = new byte[width * height];
        for (var y = 0; y < height; ++y)
        {
            for (var x = 0; x < width; ++x)
            {
                var colour = canvas[left + x, top + y];
                pixels[y * width + x] = previous != null && previous[left + x, top + y] == colour
                    ? transparent
                    : palette[colour];
            }
        }

        using var image = new MemoryStream();
        image.WriteByte(0x2C);
        WriteShort(image, left);
        WriteShort(image, top);
        WriteShort(image, width);
        WriteShort(image, height);
        image.WriteByte(0); // No local palette
        image.WriteByte((byte)bitsPerPixel);
        foreach (var block in Compress(pixels).Chunk(255))
        {
            image.WriteByte((byte)block.Length);
            image.Write(block);
        }

        image.WriteByte(0); // End of blocks
        return image.ToArray();
    }

    (int Left, int Top, int Width, int Height) GetChangedArea(Colour[,] canvas)
    {
        var (width, height) = (canvas.GetLength(0), canvas.GetLength(1));
        if (previous == null)
        {
            return (0, 0, width, height);
        }

        var (left, top, right, bottom) = (width, height, -1, -1);
        for (var x = 0; x < width; ++x)
        {
            for (var y = 0; y < height; ++y)
            {
                if (canvas[x, y] != previous[x, y])
                {
                    (left, right) = (Math.Min(left, x), Math.Max(right, x));
                    (top, bottom) = (Math.Min(top, y), Math.Max(bottom, y));
                }
            }
        }

        // Frames can't be empty, so use a single pixel if nothing changed
        return right < 0 ? (0, 0, 1, 1) : (left, top, right - left + 1, bottom - top + 1);
    }

    // GIF's variant of LZW: codes start just wide enough for the palette plus two control codes, and get
    // wider as the table of known sequences grows. The table is cleared whenever it fills up.
    byte[] Compress(byte[] pixels)
    {
        var clearCode = 1 << bitsPerPixel;
        var endCode = clearCode + 1;

        var bytes = new List<byte>();
        var buffer = 0;
        var bufferedBits = 0;

        var sequences = new Dictionary<(int Prefix, byte Next), int>();
        var nextCode = endCode + 1;
        var codeWidth = bitsPerPixel + 1;

        void WriteCode(int code)
        {
            buffer |= code << bufferedBits;
            bufferedBits += codeWidth;
            while (bufferedBits >= 8)
            {
                bytes.Add((byte)buffer);
                buffer >>= 8;
                bufferedBits -= 8;
            }
        }

        WriteCode(clearCode);
        int current = pixels[0];
        foreach (var pixel in pixels.Skip(1))
        {
            if (sequences.TryGetValue((current, pixel), out var extended))
            {
                current = extended;
                continue;
            }

            WriteCode(current);

            if (nextCode == MaxCodes)
            {
                WriteCode(clearCode);
                sequences.Clear();
                nextCode = endCode + 1;
                codeWidth = bitsPerPixel + 1;
            }
            else
            {
                // The decoder adds each entry one code later than this, so codes widen just after the table outgrows them
                if (nextCode == 1 << codeWidth)
                {
                    ++codeWidth;
                }

                sequences[(current, pixel)] = nextCode++;
            }

            current = pixel;
        }

        WriteCode(current);
        if (nextCode == 1 << codeWidth && nextCode < MaxCodes)
        {
            ++codeWidth;
        }

        WriteCode(endCode);
        if (bufferedBits > 0)
        {
            bytes.Add((byte)buffer);
        }

        return bytes.ToArray();
    }

    static void WriteShort(Stream stream, int value)
    {
        stream.Write([(byte)value, (byte)(value >> 8)]);
    }
}
