using System.Numerics;

/// <summary>
/// The materials' pictures. Colours are stored around an average of <see cref="Even"/>, so that a tint is the colour
/// a surface ends up with. Alpha of the colour is how smooth it is. Normal maps keep x and y, and in blue how open the spot is.
/// </summary>
static class Textures
{
    public const float Even = 0.6f;         // the average of a tinted picture, linear
    public const int BoardRows = 32, BoardPixels = 48, BoardLength = 3072;
    public const float BoardWidth = 0.082f, BoardRepeat = BoardLength / (BoardPixels / BoardWidth);     // metres

    static Img Read(string sources, string id, string what, bool data = true) =>
        Img.Load(Directory.EnumerateFiles(Path.Combine(sources, id), $"*_{what}.jpg").First(), data);

    static float Clamp(float v) => Math.Clamp(v, 0f, 1f);

    /// <summary>From a height map in metres (wraps around).</summary>
    static Img Normals(int w, int h, float[] height, float metresPerPixel, Func<int, float> open)
    {
        var made = new Img(w, h);
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                float H(int xx, int yy) => height[(yy + h) % h * w + (xx + w) % w];
                float dx = (H(x + 1, y) - H(x - 1, y)) / (2f * metresPerPixel), dy = (H(x, y - 1) - H(x, y + 1)) / (2f * metresPerPixel);    // v goes up
                var n = Vector3.Normalize(new Vector3(-dx, -dy, 1f));
                made.P[y * w + x] = new Vector4(n.X * 0.5f + 0.5f, n.Y * 0.5f + 0.5f, open(y * w + x), 1f);
            }
        });
        return made;
    }

    static float Luma(Vector4 c) => Img.Luma(c);

    public static void Make(string sources, string wood, string to)
    {
        Parallel.Invoke(
            () => Boards(wood, sources, to), () => Bricks(sources, to), () => Vinyl(sources, to), () => Deck(sources, to),
            () => Rubber(sources, to), () => Paint(sources, to), () => Timber(sources, to), () => Marks(sources, to), () => Cloth(sources, to));
    }

    // ---- the court's boards ----

    /// <summary>
    /// The wood is the picture from the ice skin the first dodgeball servers used. Its rows of boards are cut out and
    /// stacked again, so that the floor can take any row for any board. The relief is made from what is in the rows.
    /// </summary>
    static void Boards(string wood, string sources, string to)
    {
        var from = Img.Load(wood);
        // Seams between the rows, every 47.85 pixels
        const float first = 44f, step = (2008f - 44f) / 41f;
        const int rows = BoardRows, px = BoardPixels, w = BoardLength, h = rows * px;
        var scan = Read(sources, "WoodFloor051", "Color", false); var scanRough = Read(sources, "WoodFloor051", "Roughness");
        var color = new Img(w, h);
        // The rows at the bottom of the picture are cut off, and some are doubles: take the 32 that vary most.
        var pick = Enumerable.Range(0, 40).OrderByDescending(r => Spread(from, first + r * step, step)).Take(rows).OrderBy(r => r).ToArray();
        var average = from.Average();
        var ends = new float[rows][];       // how likely a board ends here
        Parallel.For(0, rows, r =>
        {
            float top = first + pick[r] * step;
            for (int y = 0; y < px; y++) for (int x = 0; x < w; x++)
                color[x, r * px + y] = from.At(x + 0.5f, top + 1.5f + (y + 0.5f) * (step - 3f) / px);
            // A board's end is a line across the row where the colour changes for good.
            var column = new Vector4[w];
            for (int x = 0; x < w; x++) { var sum = Vector4.Zero; for (int y = 6; y < px - 6; y++) sum += color[x, r * px + y]; column[x] = sum / (px - 12); }
            var change = new float[w];
            for (int x = 0; x < w; x++)
            {
                Vector4 a = default, b = default; for (int k = 2; k < 26; k++) { a += column[(x - k + w) % w]; b += column[(x + k) % w]; }
                var near = column[(x + 2) % w] - column[(x - 2 + w) % w]; var far = (b - a) / 24f;
                change[x] = MathF.Abs(Luma(near)) * MathF.Abs(Luma(far));
            }
            ends[r] = change;
        });
        // Each row in boards: the strongest changes, at least 0.35 m apart, at most 1.6 m
        var board = new int[w * rows]; var tilt = new List<Vector4>();
        float perMetre = px / BoardWidth;
        for (int r = 0; r < rows; r++)
        {
            var cuts = new List<int>();
            foreach (int x in Enumerable.Range(0, w).OrderByDescending(x => ends[r][x]))
            {
                if (cuts.Count >= (int)(w / perMetre / 0.62f)) break;
                if (cuts.All(c => Math.Min(Math.Abs(c - x), w - Math.Abs(c - x)) > 0.35f * perMetre)) cuts.Add(x);
            }
            cuts.Sort();
            for (int i = 0; i < cuts.Count; i++)
            {
                int start = cuts[i], end = cuts[(i + 1) % cuts.Count]; if (end <= start) end += w;
                int id = tilt.Count;
                // Slope along and across, how hollow it has dried, and how worn
                tilt.Add(new Vector4((Model.Random(id, 1) - 0.5f) * 0.012f, (Model.Random(id, 2) - 0.5f) * 0.03f, (Model.Random(id, 3) - 0.35f) * 0.00035f, Model.Random(id, 4)));
                for (int x = start; x < end; x++) board[r * w + x % w] = id;
            }
        }
        // Height: hollow across the board, a groove on both sides and at its ends, and the grain
        var height = new float[w * h]; var open = new float[w * h]; float pixel = 1f / perMetre;
        var soft = color.Blur(3, 1);
        Parallel.For(0, h, y =>
        {
            int r = y / px; float across = (y % px + 0.5f) / px;       // 0..1
            for (int x = 0; x < w; x++)
            {
                int id = board[r * w + x]; var t = tilt[id];
                float side = MathF.Min(across, 1f - across) * BoardWidth;
                float end = BoardWidth;
                for (int k = 1; k <= 3; k++) if (board[r * w + (x + k) % w] != id || board[r * w + (x - k + w) % w] != id) { end = (k - 0.5f) * pixel; break; }
                float groove = MathF.Exp(-side / 0.0011f) * 0.00055f + MathF.Exp(-end / 0.001f) * 0.0004f;
                float grain = (Luma(color[x, y]) - Luma(soft[x, y])) / MathF.Max(0.05f, Luma(soft[x, y]));
                height[y * w + x] = t.Z * 4f * (across - 0.5f) * (across - 0.5f) - groove + Math.Clamp(grain, -0.5f, 0.5f) * 0.00007f;
                open[y * w + x] = Clamp(1f - 0.62f * MathF.Exp(-side / 0.0013f) - 0.5f * MathF.Exp(-end / 0.0011f));
            }
        });
        var normals = new Img(w, h);
        Parallel.For(0, h, y =>
        {
            int r = y / px, y0 = r * px;
            for (int x = 0; x < w; x++)
            {
                float H(int xx, int yy) => height[Math.Clamp(yy, y0, y0 + px - 1) * w + (xx + w) % w];
                var t = tilt[board[r * w + x]];
                float dx = (H(x + 1, y) - H(x - 1, y)) / (2f * pixel) + t.X, dy = (H(x, y - 1) - H(x, y + 1)) / (2f * pixel) + t.Y;
                // Kept four times as steep as it is: eight bits are few for something this flat. The floor's shader divides.
                normals.P[y * w + x] = new Vector4(Clamp(-dx * 4f * 0.5f + 0.5f), Clamp(-dy * 4f * 0.5f + 0.5f), open[y * w + x], 1f);
            }
        });
        // Smoothness: lacquer, a little duller where the grain is dark and on worn boards
        var made = color.Each((x, y, c) =>
        {
            int r = y / px; var t = tilt[board[r * w + x]];
            float rough = scanRough[(int)(x * 1.7f) % scanRough.W, (int)(y * 1.7f) % scanRough.H].X;
            float dark = Clamp(1f - Luma(c) / Luma(average));
            c.W = Clamp(0.86f - dark * 0.16f - (rough - 0.5f) * 0.25f - t.W * 0.07f);
            return c;
        });
        made.Save(Path.Combine(to, "boards.png"));
        normals.Save(Path.Combine(to, "boards_n.png"), true);
        Court(made, normals, average, sources, to);
        Console.WriteLine($"boards: {tilt.Count} boards in {rows} rows, average {average.X:0.000} {average.Y:0.000} {average.Z:0.000}");
        _ = scan;
    }

    static float Spread(Img from, float top, float step)
    {
        double sum = 0, squares = 0; int n = 0;
        for (float y = top + 6; y < top + step - 6; y += 4) for (int x = 0; x < from.W; x += 7) { float v = Luma(from.At(x, y)); sum += v; squares += v * v; n++; }
        return (float)(squares / n - sum / n * (sum / n));
    }

    public const float Stretch = 3.4f;      // metres of one row of the picture before the floor goes on with another

    static uint Mix(uint h) { unchecked { h *= 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return h; } }

    /// <summary>
    /// Which row of the picture the court shows at a place, how far along it, and how far it is to where the next one
    /// begins. The floor's shader does the same sum.
    /// </summary>
    public static (int row, float along, float toEnd) Pick(int board, float z)
    {
        unchecked
        {
            uint line = Mix((uint)(board + 4096));
            float cell = z / Stretch + (line & 1023) / 1024f + 64f; int part = (int)MathF.Floor(cell);
            uint h = Mix(line ^ (uint)part * 40503u);
            float along = z / BoardRepeat * ((h >> 20 & 1) == 1 ? -1f : 1f) + (h >> 8 & 1023) / 1024f;
            float f = cell - part;
            return ((int)(h % BoardRows), along - MathF.Floor(along), MathF.Min(f, 1f - f) * Stretch);
        }
    }

    /// <summary>
    /// The whole court from far away, where single boards are smaller than a pixel. The same boards as close by,
    /// so that one goes over into the other unseen. Alpha: dirt and wear, for both.
    /// </summary>
    static void Court(Img boards, Img normals, Vector4 average, string sources, string to)
    {
        const int w = 2048, h = 1024;     // along, across
        const float length = 2f * Hall.HL, width = 2f * Hall.HW;
        // Rows first, small: what one metre of each row looks like
        int sw = BoardLength / 16; var rows = new Vector4[BoardRows * sw];
        for (int r = 0; r < BoardRows; r++) for (int x = 0; x < sw; x++)
        {
            var sum = Vector4.Zero; for (int y = 0; y < BoardPixels; y++) for (int k = 0; k < 16; k++) sum += boards[x * 16 + k, r * BoardPixels + y] * (0.35f + 0.65f * normals[x * 16 + k, r * BoardPixels + y].Z); rows[r * sw + x] = sum / (BoardPixels * 16f);
        }
        var smear = Read(sources, "SurfaceImperfections013", "Color"); var blotch = Read(sources, "Concrete046", "Roughness").Resize(512, 512).Blur(4);
        float blotchAverage = blotch.Average().X;
        var made = new Img(w, h);
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                float X = ((y + 0.5f) / h - 0.5f) * width, Z = ((x + 0.5f) / w - 0.5f) * length;
                var sum = Vector4.Zero; const int n = 6;
                for (int k = 0; k < n; k++)
                {
                    float at = (X + ((k + 0.5f) / n - 0.5f) * width / h) / BoardWidth; int board = (int)MathF.Floor(at);
                    var (row, along, _) = Pick(board, Z);
                    float sx = along * sw - 0.5f; int i = (int)MathF.Floor(sx); float f = sx - i;
                    sum += Vector4.Lerp(rows[row * sw + (i + sw) % sw], rows[row * sw + (i + 1) % sw], f);
                }
                sum /= n;
                // Worn dull where people stand and turn: around the middle, along the back lines, in front of the goals. Dust along the walls.
                float wall = MathF.Min(Hall.HW - MathF.Abs(X), Hall.HL - MathF.Abs(Z));
                float use = 0.55f * MathF.Exp(-(X * X / 90f + Z * Z / 60f)) + 0.5f * MathF.Exp(-MathF.Pow((MathF.Abs(Z) - 26.5f) / 4f, 2f) - X * X / 260f) + 0.45f * MathF.Exp(-(X * X / 14f + MathF.Pow(MathF.Abs(Z) - 38.5f, 2f) / 7f));
                float spots = blotch.Uv(Z / 23f, X / 23f).X / blotchAverage - 1f, fine = blotch.Uv(Z / 6.1f + 0.3f, X / 6.1f).X / blotchAverage - 1f;
                float dirt = Clamp(0.1f + 0.34f * use + 0.9f * spots * (0.4f + use) + 0.5f * fine * (0.3f + use) + 0.3f * MathF.Exp(-wall / 0.35f));
                made.P[y * w + x] = new Vector4(sum.X, sum.Y, sum.Z, dirt);
            }
        });
        made.Save(Path.Combine(to, "court.png"));
        _ = smear; _ = average;
    }

    // ---- the rest ----

    static void Bricks(string sources, string to)
    {
        // Old brick under many coats of paint. The picture is a wall of 1.55 m, used at 2.4: the size of blocks.
        Img color = Read(sources, "PaintedBricks004", "Color", false), normal = Read(sources, "PaintedBricks004", "NormalGL"), rough = Read(sources, "PaintedBricks004", "Roughness"), shade = Read(sources, "PaintedBricks004", "AmbientOcclusion"), height = Read(sources, "PaintedBricks004", "Displacement");
        var wide = color.Blur(90); var low = height.Blur(24);
        var average = color.Average(); float roughAverage = rough.Average().X;
        var made = color.Each((x, y, c) =>
        {
            float local = Luma(c) / MathF.Max(0.01f, Luma(wide[x, y]));        // without the big stains
            float hollow = Clamp((low[x, y].X - height[x, y].X) * 5f);          // dust in the joints
            float v = Even * (0.55f + 0.45f * Math.Clamp(local, 0.4f, 1.5f)) * (0.72f + 0.28f * shade[x, y].X) * (1f - 0.2f * hollow);
            return new Vector4(v, v * (1f - 0.012f * hollow), v * (1f - 0.035f * hollow), Clamp(0.52f - (rough[x, y].X - roughAverage) * 0.8f - hollow * 0.2f));
        });
        Balance(made); made.Resize(1024, 1024).Save(Path.Combine(to, "block.png"));
        normal.Each((x, y, n) => new Vector4(Clamp((n.X - 0.5f) * 0.8f + 0.5f), Clamp((n.Y - 0.5f) * 0.8f + 0.5f), 0.3f + 0.7f * shade[x, y].X, 1f)).Save(Path.Combine(to, "block_n.png"), true);
        _ = average;
    }

    static void Vinyl(string sources, string to)
    {
        Img normal = Read(sources, "Leather037", "NormalGL").Resize(512, 512), height = Read(sources, "Leather037", "Displacement").Resize(512, 512), smear = Read(sources, "Fingerprints002", "Color").Resize(512, 512);
        var low = height.Blur(6); float smearAverage = smear.Average().X;
        var made = height.Each((x, y, h) =>
        {
            float v = Even * (1f + 0.35f * Math.Clamp((h.X - low[x, y].X) * 4f, -0.5f, 0.5f));
            return new Vector4(v, v, v, Clamp(0.62f + (h.X - low[x, y].X) * 0.6f - (smear[x, y].X - smearAverage) * 0.35f));
        });
        Balance(made); made.Save(Path.Combine(to, "vinyl.png"));
        normal.Each((x, y, n) => new Vector4(Clamp((n.X - 0.5f) * 0.55f + 0.5f), Clamp((n.Y - 0.5f) * 0.55f + 0.5f), 0.8f + 0.2f * Clamp(0.5f + (height[x, y].X - low[x, y].X) * 5f), 1f)).Save(Path.Combine(to, "vinyl_n.png"), true);
    }

    static void Deck(string sources, string to)
    {
        Img color = Read(sources, "CorrugatedSteel007A", "Color", false).Resize(1024, 1024), normal = Read(sources, "CorrugatedSteel007A", "NormalGL").Resize(1024, 1024), shade = Read(sources, "CorrugatedSteel007A", "AmbientOcclusion").Resize(1024, 1024), rough = Read(sources, "CorrugatedSteel007A", "Roughness").Resize(1024, 1024);
        float average = Luma(color.Average());
        var made = color.Each((x, y, c) => { float v = Even * MathF.Pow(Luma(c) / average, 0.8f) * (0.45f + 0.55f * shade[x, y].X); return new Vector4(v, v, v, Clamp(0.55f - (rough[x, y].X - 0.5f) * 0.5f)); });
        Balance(made); made.Save(Path.Combine(to, "deck.png"));
        normal.Each((x, y, n) => new Vector4(n.X, n.Y, 0.25f + 0.75f * shade[x, y].X, 1f)).Save(Path.Combine(to, "deck_n.png"), true);
    }

    static void Rubber(string sources, string to)
    {
        Img color = Read(sources, "Rubber003", "Color", false), normal = Read(sources, "Rubber003", "NormalGL");
        float average = Luma(color.Average()); var stains = Read(sources, "Concrete046", "Roughness").Resize(1024, 1024).Blur(6); float stainsAverage = stains.Average().X;
        // Tiles of 0.75 m: two to a side of the picture's 1.5, each turned its own way
        int n = color.W / 2;
        var made = color.Each((x, y, _) =>
        {
            int tx = x / n, ty = y / n, k = tx + ty * 2; int lx = x % n, ly = y % n; (lx, ly) = k switch { 0 => (lx, ly), 1 => (ly, n - 1 - lx), 2 => (n - 1 - lx, ly), _ => (n - 1 - ly, lx) };
            var c = color[lx * 2, ly * 2]; float seam = MathF.Min(MathF.Min(x % n, n - 1 - x % n), MathF.Min(y % n, n - 1 - y % n));
            float flecks = MathF.Pow(Luma(c) / average, 0.6f), v = Even * (0.68f + 0.32f * flecks) * (seam < 1.5f ? 0.55f : 1f) * (1f + (Model.Random(k, 5) - 0.5f) * 0.12f) * (1f + 0.8f * (stains[x, y].X / stainsAverage - 1f));
            return new Vector4(v * 0.99f, v, v * 1.01f, 0.32f + 0.5f * (stains[x, y].X / stainsAverage - 1f));
        });
        Balance(made); made.Save(Path.Combine(to, "rubber.png"));
        normal.Each((x, y, v) => { float seam = MathF.Min(MathF.Min(x % n, n - 1 - x % n), MathF.Min(y % n, n - 1 - y % n)); return new Vector4(v.X, v.Y, seam < 1.5f ? 0.5f : 1f, 1f); }).Save(Path.Combine(to, "rubber_n.png"), true);
    }

    static void Paint(string sources, string to)
    {
        // Paint on steel and wood: nearly even, with the finest orange peel, some dust, a few scratches
        Img normal = Read(sources, "PaintedMetal004", "NormalGL"), scratch = Read(sources, "PaintedMetal004", "Opacity"), smear = Read(sources, "SurfaceImperfections003", "Color").Resize(1024, 1024);
        float smearAverage = smear.Average().X;
        var made = normal.Each((x, y, _) =>
        {
            float dust = smear[x, y].X / smearAverage - 1f, bare = 1f - scratch[x, y].X;
            float v = Even * (1f + 0.06f * Math.Clamp(dust, -1f, 1f) - 0.1f * bare);
            return new Vector4(v, v, v * (1f - 0.01f * dust), Clamp(0.55f - 0.12f * dust - 0.15f * bare));
        });
        Balance(made); made.Resize(512, 512).Save(Path.Combine(to, "paint.png"));
        normal.Each((x, y, n) => new Vector4(Clamp((n.X - 0.5f) * 0.4f + 0.5f), Clamp((n.Y - 0.5f) * 0.4f + 0.5f), 1f, 1f)).Resize(512, 512).Save(Path.Combine(to, "paint_n.png"), true);
    }

    static void Timber(string sources, string to)
    {
        // Lacquered beech for benches and wall bars: long grain without seams, from the insides of scanned boards
        Img color = Read(sources, "WoodFloor062", "Color", false), rough = Read(sources, "WoodFloor062", "Roughness");
        // The strips run along x or y? Along the one that changes least.
        double alongX = 0, alongY = 0; for (int y = 0; y < color.H; y += 7) for (int x = 0; x < color.W; x += 7) { alongX += MathF.Abs(Luma(color[x + 3, y] - color[x, y])); alongY += MathF.Abs(Luma(color[x, y + 3] - color[x, y])); }
        bool turn = alongY < alongX;
        var blurred = color.Blur(60); var average = color.Average();
        var made = new Img(1024, 256);
        Parallel.For(0, made.H, y => { for (int x = 0; x < made.W; x++) { int sx = x * 2, sy = 300 + y; var c = turn ? color[sy, sx] : color[sx, sy]; var b = turn ? blurred[sy, sx] : blurred[sx, sy]; float v = Even * Math.Clamp(Luma(c) / Luma(b), 0.4f, 1.6f); made.P[y * made.W + x] = new Vector4(v * 1.01f, v, v * 0.97f, Clamp(0.6f - ((turn ? rough[sy, sx] : rough[sx, sy]).X - 0.5f) * 0.3f)); } });
        // Seamless across: fade the top into the bottom
        for (int y = 0; y < 48; y++) for (int x = 0; x < made.W; x++) { float k = 0.5f + 0.5f * y / 48f; var a = made[x, y]; var b = made[x, made.H - 1 - y]; made[x, y] = Vector4.Lerp(b, a, k); made[x, made.H - 1 - y] = Vector4.Lerp(a, b, k); }
        Balance(made); made.Save(Path.Combine(to, "timber.png"));
        var height = new float[made.W * made.H]; for (int i = 0; i < height.Length; i++) height[i] = Luma(made.P[i]) * 0.00035f;
        Normals(made.W, made.H, height, 1f / 1024f, _ => 1f).Save(Path.Combine(to, "timber_n.png"), true);
    }

    static void Cloth(string sources, string to)
    {
        var normal = Read(sources, "Fabric030", "NormalGL"); var shade = Read(sources, "Fabric030", "AmbientOcclusion");
        normal.Each((x, y, n) => new Vector4(Clamp((n.X - 0.5f) * 0.6f + 0.5f), Clamp((n.Y - 0.5f) * 0.6f + 0.5f), 0.5f + 0.5f * shade[x, y].X, 1f)).Resize(512, 512).Save(Path.Combine(to, "cloth_n.png"), true);
    }

    /// <summary>Scuffs (red), smears (green), soft spots (blue): laid over everything at sizes that don't fit each other, against repeats.</summary>
    static void Marks(string sources, string to)
    {
        Img scuffs = Read(sources, "SurfaceImperfections013", "Color").Resize(1024, 1024), smears = Read(sources, "SurfaceImperfections003", "Color").Resize(1024, 1024), spots = Read(sources, "Concrete046", "Roughness").Resize(1024, 1024).Blur(5);
        float Low(Img i, float share) { var v = new float[i.P.Length / 16]; for (int k = 0; k < v.Length; k++) v[k] = i.P[k * 16].X; Array.Sort(v); return v[(int)(share * (v.Length - 1))]; }
        var range = new[] { scuffs, smears, spots }.Select(i => (Low(i, 0.02f), Low(i, 0.98f))).ToArray();
        float Stretch(float v, int k) => Clamp((v - range[k].Item1) / MathF.Max(1e-4f, range[k].Item2 - range[k].Item1));
        scuffs.Each((x, y, s) => new Vector4(Stretch(s.X, 0), Stretch(smears[x, y].X, 1), Stretch(spots[x, y].X, 2), 1f)).Save(Path.Combine(to, "marks.png"), true);
        Console.WriteLine("marks: " + string.Join(", ", range.Select(r => $"{r.Item1:0.00}..{r.Item2:0.00}")));
    }

    /// <summary>Scales a picture so that its average is <see cref="Even"/>.</summary>
    static void Balance(Img img)
    {
        for (int pass = 0; pass < 3; pass++)
        {
            float k = Even / Luma(img.Average());
            for (int i = 0; i < img.P.Length; i++) { var p = img.P[i]; img.P[i] = new Vector4(MathF.Min(1f, p.X * k), MathF.Min(1f, p.Y * k), MathF.Min(1f, p.Z * k), p.W); }
        }
    }
}
