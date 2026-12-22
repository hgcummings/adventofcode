using System.Diagnostics;
using System.Runtime.CompilerServices;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing.Processors.Quantization;

namespace HGC.AOC._2026._09;

static class Visualisation
{
    const int Scale = 2;
    const int SpriteSize = 3;
    const int CellSize = SpriteSize * Scale;

    // GIF delays are in 1/100s, and 2 (i.e. 50fps) is the shortest that viewers reliably respect
    const int FrameDelay = 2;
    const int FinalFrameDelay = 500;

    // Longer gaps between changes (e.g. while region completions are enumerated) are cut to this
    const int MaxPauseDelay = 1000;

    // Fixed pause between phases of the solution
    const int PhasePauseDelay = 100;

    // Number of frames held in memory at once
    const int BatchSize = 50;

    const int BarHeight = 36;
    const int TextScale = 3;
    const int TextMargin = 8;

    const char Unset = '0';
    const char ActiveRegion = '+';

    const byte GifTrailer = 0x3B;
    const int LoopExtensionLength = 19;
    static ReadOnlySpan<byte> LoopExtensionStart => [0x21, 0xFF, 0x0B];

    static readonly Rgba32 PipeColour = new(0xff, 0xd8, 0x00);
    static readonly Rgba32 BarColour = new(0x20, 0x20, 0x20);
    static readonly Rgba32 TextColour = new(0xff, 0xff, 0xff);
    static readonly Rgba32 LoopColour = new(0xff, 0x00, 0x00);
    static readonly Rgba32 CompletionColour = new(0x00, 0x80, 0xff);

    public static void Save(
        List<Part2.BoardRow> board,
        List<Part2.RegionEnumeration> regionEnumerations,
        List<Part2.FailedAttempt> failedAttempts,
        (string Name, long End, int SlowdownFactor, bool PauseAfter)[] phases,
        string fileName = "part2.gif")
    {
        var directory = SourceDirectory();
        var sprites = "|-F7LJ#0+".ToDictionary(
            c => c,
            c => LoadSprite(Path.Combine(directory, "sprites", $"{(c == '|' ? 'I' : c)}.png")));

        var loopSprites = sprites.ToDictionary(s => s.Key, s => Recolour(s.Value, LoopColour));
        var completionSprites = sprites.ToDictionary(s => s.Key, s => Recolour(s.Value, CompletionColour));

        // Group cells and failed attempts by the frame in which they appear
        var playbackPositions = GetPlaybackPositions(
            board.SelectMany(row => Enumerable.Range(0, row.Count).Select(row.GetTimestamp))
                .Concat(regionEnumerations.SelectMany(e => new[] { e.StartedAt, e.CompletedAt }))
                .Concat(failedAttempts.Select(a => a.Timestamp)),
            phases);

        int GetFrameNumber(long timestamp) => (int)playbackPositions[timestamp];

        var changes = new Dictionary<int, List<(int X, int Y)>>();
        for (var y = 0; y < board.Count; ++y)
        {
            for (var x = 0; x < board[y].Count; ++x)
            {
                var frameNumber = GetFrameNumber(board[y].GetTimestamp(x));
                if (!changes.TryGetValue(frameNumber, out var cells))
                {
                    changes[frameNumber] = cells = [];
                }

                cells.Add((x, y));
            }
        }

        var attempts = failedAttempts.ToLookup(a => GetFrameNumber(a.Timestamp));

        // Regions are highlighted in every frame during which their completions were being enumerated
        var activeRegions = regionEnumerations
            .SelectMany(e =>
            {
                var firstFrame = GetFrameNumber(e.StartedAt);
                return Enumerable.Range(firstFrame, GetFrameNumber(e.CompletedAt) - firstFrame + 1)
                    .Select(frameNumber => (FrameNumber: frameNumber, e.Region));
            })
            .ToLookup(e => e.FrameNumber, e => e.Region);

        // Finish on a frame with no changes, showing just the completed board
        var finalFrameNumber = (int)playbackPositions.Values.Max() + 1;

        using var canvas = new Image<Rgba32>(board[0].Count * CellSize, board.Count * CellSize + BarHeight);
        for (var y = 0; y < board.Count; ++y)
        {
            for (var x = 0; x < board[y].Count; ++x)
            {
                DrawSprite(canvas, sprites[Unset], x, y);
            }
        }

        var current = new char[board[0].Count, board.Count];
        var highlighted = new HashSet<(int X, int Y)>();

        var palette = sprites.Values
            .Concat(loopSprites.Values)
            .Concat(completionSprites.Values)
            .SelectMany(s => s.Cast<Rgba32>())
            .Concat([BarColour, TextColour])
            .Distinct()
            .Select(c => Color.FromPixel(c))
            .ToArray();
        var encoder = new GifEncoder
        {
            ColorTableMode = FrameColorTableMode.Global,
            Quantizer = new PaletteQuantizer(palette, new QuantizerOptions { Dither = null })
        };

        var path = Path.Combine(directory, fileName);
        using var output = File.Create(path);
        var batch = CreateBatch(canvas.Size);

        // Failed attempts are shown while they're being checked, i.e. from the previous failure (or the start
        // of the phase) up to the frame in which they failed
        var upcomingAttempts = new Queue<(int FrameNumber, long PhaseStart)>(attempts
            .OrderBy(g => g.Key)
            .Select(g => (g.Key, phases.Select(p => p.End).Where(end => end < g.First().Timestamp).Append(0).Max())));
        int? previousAttemptFrame = null;

        var clock = new PlaybackClock(playbackPositions);
        var frameCount = 0;
        var previousBar = ("", "");
        ImageFrame<Rgba32>? frame = null;
        for (var frameNumber = 0; frameNumber <= finalFrameNumber; ++frameNumber)
        {
            var isFinal = frameNumber == finalFrameNumber;
            var time = isFinal ? phases[^1].End : clock.GetTimestamp(frameNumber + 1);
            var bar = (
                isFinal ? "SOLVED" : phases.First(p => time <= p.End).Name,
                $"{time * 1000.0 / Stopwatch.Frequency:F0} ms");

            while (upcomingAttempts.Count > 0 && upcomingAttempts.Peek().FrameNumber < frameNumber)
            {
                upcomingAttempts.Dequeue();
            }

            int? attemptFrame = upcomingAttempts.TryPeek(out var upcoming) && time > upcoming.PhaseStart
                ? upcoming.FrameNumber
                : null;
            var hasChanges = changes.TryGetValue(frameNumber, out var cells)
                || attemptFrame != previousAttemptFrame
                || !activeRegions[frameNumber].SequenceEqual(activeRegions[frameNumber - 1]);
            previousAttemptFrame = attemptFrame;

            // If nothing is different then show the previous frame for longer
            if (frame != null && !isFinal && !hasChanges && bar == previousBar)
            {
                frame.Metadata.GetGifMetadata().FrameDelay += FrameDelay;
                continue;
            }

            if (bar != previousBar)
            {
                DrawBar(canvas, bar.Item1, bar.Item2);
                previousBar = bar;
            }

            foreach (var (x, y) in cells ?? [])
            {
                current[x, y] = board[y][x];
                DrawSprite(canvas, sprites[board[y][x]], x, y);
            }

            if (hasChanges)
            {
                foreach (var (x, y) in highlighted)
                {
                    DrawSprite(canvas, sprites[current[x, y] == default ? Unset : current[x, y]], x, y);
                }

                highlighted.Clear();

                foreach (var point in activeRegions[frameNumber].SelectMany(region => region))
                {
                    DrawSprite(canvas, sprites[ActiveRegion], point.X, point.Y);
                    highlighted.Add((point.X, point.Y));
                }

                var shownAttempts = attemptFrame is { } key ? attempts[key].ToList() : [];
                foreach (var attempt in shownAttempts)
                {
                    foreach (var (point, value) in attempt.Completion)
                    {
                        DrawSprite(canvas, completionSprites[value], point.X, point.Y);
                        highlighted.Add((point.X, point.Y));
                    }
                }

                // Draw loops last, so that they take precedence over completions
                foreach (var attempt in shownAttempts)
                {
                    foreach (var point in attempt.Visited)
                    {
                        var value = attempt.Completion.TryGetValue(point, out var attempted)
                            ? attempted
                            : board[point.Y][point.X];
                        DrawSprite(canvas, loopSprites[value], point.X, point.Y);
                        highlighted.Add((point.X, point.Y));
                    }
                }
            }

            if (batch.Frames.Count > BatchSize)
            {
                AppendBatch(output, batch, encoder);
                batch.Dispose();
                batch = CreateBatch(canvas.Size);
            }

            frame = batch.Frames.AddFrame(canvas.Frames.RootFrame);
            frame.Metadata.GetGifMetadata().FrameDelay = isFinal ? FinalFrameDelay : FrameDelay;
            ++frameCount;
        }

        AppendBatch(output, batch, encoder);
        batch.Dispose();
        output.WriteByte(GifTrailer);

        Console.WriteLine(
            $"Saved {frameCount} frames ({finalFrameNumber * FrameDelay / 100.0}s + hold) to {path}");
    }

    static Image<Rgba32> CreateBatch(Size size)
    {
        var batch = new Image<Rgba32>(size.Width, size.Height);
        batch.Metadata.GetGifMetadata().RepeatCount = 0; // Loop forever
        return batch;
    }

    // Encodes the batch as a GIF of its own, then appends its frames to the output. This works because
    // every batch has the same size and global palette, so only the first batch's header is needed.
    static void AppendBatch(Stream output, Image<Rgba32> batch, GifEncoder encoder)
    {
        batch.Frames.RemoveFrame(0); // The blank frame that the image was created with

        using var stream = new MemoryStream();
        batch.SaveAsGif(stream, encoder);
        var bytes = stream.ToArray().AsSpan();

        // 13 byte header, then a table of 2^(n+1) 3-byte colours, where n is the low 3 bits of byte 10
        var headerLength = 13 + 3 * (2 << (bytes[10] & 0b111));
        if (output.Position == 0)
        {
            output.Write(bytes[..headerLength]);
        }

        var body = bytes[headerLength..^1]; // Excluding the trailer
        if (output.Position > headerLength && body.StartsWith(LoopExtensionStart))
        {
            body = body[LoopExtensionLength..];
        }

        output.Write(body);
    }

    // Maps each timestamp to its position in the playback, in frames. Each phase is slowed down by its own
    // factor. Gaps are cut to MaxPauseDelay, except for those containing the end of a phase with
    // PauseAfter set, which always last PhasePauseDelay.
    static Dictionary<long, double> GetPlaybackPositions(
        IEnumerable<long> timestamps, (string Name, long End, int SlowdownFactor, bool PauseAfter)[] phases)
    {
        const double maxPause = (double)MaxPauseDelay / FrameDelay;
        const double phasePause = (double)PhasePauseDelay / FrameDelay;
        var framesPerTick = 100.0 / FrameDelay / Stopwatch.Frequency;

        // A gap can span several phases, in which case each part is scaled separately
        double ScaleGap(long from, long to)
        {
            var frames = 0.0;
            var phaseStart = 0L;
            foreach (var phase in phases)
            {
                var overlap = Math.Min(to, phase.End) - Math.Max(from, phaseStart);
                frames += Math.Max(0, overlap) * framesPerTick * phase.SlowdownFactor;
                phaseStart = phase.End;
            }

            return frames;
        }

        var positions = new Dictionary<long, double>();
        var previous = 0L;
        var position = 0.0;
        foreach (var timestamp in timestamps.Distinct().Order())
        {
            position += phases.Any(p => p.PauseAfter && previous <= p.End && p.End < timestamp)
                ? phasePause
                : Math.Min(ScaleGap(previous, timestamp), maxPause);
            positions[timestamp] = position;
            previous = timestamp;
        }

        return positions;
    }

    static Rgba32[,] LoadSprite(string path)
    {
        using var image = Image.Load<Rgba32>(path);
        var pixels = new Rgba32[SpriteSize, SpriteSize];
        for (var y = 0; y < SpriteSize; ++y)
        {
            for (var x = 0; x < SpriteSize; ++x)
            {
                pixels[x, y] = image[x, y];
            }
        }

        return pixels;
    }

    static Rgba32[,] Recolour(Rgba32[,] sprite, Rgba32 pipeColour)
    {
        var pixels = (Rgba32[,])sprite.Clone();
        for (var y = 0; y < SpriteSize; ++y)
        {
            for (var x = 0; x < SpriteSize; ++x)
            {
                if (pixels[x, y] == PipeColour)
                {
                    pixels[x, y] = pipeColour;
                }
            }
        }

        return pixels;
    }

    static void DrawSprite(Image<Rgba32> canvas, Rgba32[,] sprite, int cellX, int cellY)
    {
        for (var y = 0; y < CellSize; ++y)
        {
            for (var x = 0; x < CellSize; ++x)
            {
                canvas[cellX * CellSize + x, cellY * CellSize + y] = sprite[x / Scale, y / Scale];
            }
        }
    }

    static void DrawBar(Image<Rgba32> canvas, string phase, string time)
    {
        var top = canvas.Height - BarHeight;
        for (var y = top; y < canvas.Height; ++y)
        {
            for (var x = 0; x < canvas.Width; ++x)
            {
                canvas[x, y] = BarColour;
            }
        }

        var textTop = top + (BarHeight - PixelFont.Height * TextScale) / 2;
        DrawText(canvas, phase, TextMargin, textTop);
        DrawText(canvas, time, canvas.Width - TextMargin - TextWidth(time), textTop);
    }

    static int TextWidth(string text) => (text.Sum(PixelFont.Advance) - 1) * TextScale;

    static void DrawText(Image<Rgba32> canvas, string text, int left, int top)
    {
        foreach (var c in text)
        {
            for (var y = 0; y < PixelFont.Height * TextScale; ++y)
            {
                for (var x = 0; x < PixelFont.Width * TextScale; ++x)
                {
                    if (PixelFont.IsSet(c, x / TextScale, y / TextScale))
                    {
                        canvas[left + x, top + y] = TextColour;
                    }
                }
            }

            left += PixelFont.Advance(c) * TextScale;
        }
    }

    // Converts positions in the playback back to solution timestamps. Within a gap that has been cut
    // short or extended, the clock runs faster or slower so that it's right at both ends.
    class PlaybackClock(Dictionary<long, double> playbackPositions)
    {
        readonly (long Timestamp, double Position)[] points =
            playbackPositions.Select(p => (p.Key, p.Value)).Prepend((0L, 0.0)).OrderBy(p => p.Item1).ToArray();
        int next = 1;

        // Positions must be requested in ascending order
        public long GetTimestamp(double position)
        {
            while (next < points.Length && points[next].Position < position)
            {
                ++next;
            }

            if (next == points.Length)
            {
                return points[^1].Timestamp;
            }

            var (from, to) = (points[next - 1], points[next]);
            var fraction = (position - from.Position) / (to.Position - from.Position);
            return from.Timestamp + (long)(fraction * (to.Timestamp - from.Timestamp));
        }
    }

    static string SourceDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
}
