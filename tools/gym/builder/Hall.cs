using System.Numerics;
using static Model;

/// <summary>The gym, around the parts of the arena that stay: lamps, bleachers, scoreboards, speakers and goals.</summary>
sealed class Hall
{
    // The playing area. Its walls are where the server's are.
    public const float HW = 22.5f, HL = 45.75f;
    // The hall around it, just inside where the arena's shell was. The scoreboards hang on the end walls.
    public const float HX = 33.7f, HZ = 52.55f, Roof = 13.2f;
    public const float Floor = 0.03f, WallY = 1.25f, NetY = 3.6f, NetBack = 0.13f, Gallery = 3.7f, PadsY = 2.02f, Sill = 6.2f, Head = 9f, WindowGap = 1.1f;
    public const int Rows = 10;
    public const float OuterLamp = 22.5f, InnerLamp = 7.58f;
    public static float LampZ(int row) => -46.91f + row * 10.425f;
    const float Under = 0.012f;     // the floor outside the court

    // Colours as they should look in good light
    static readonly Vector4 Cream = Rgb(222, 215, 196), Slate = Rgb(108, 124, 142), Navy = Rgb(38, 60, 122), Red = Rgb(150, 36, 38), Gold = Rgb(204, 154, 44);
    static readonly Vector4 Steel = Rgb(96, 102, 110), Dark = Rgb(44, 46, 52), Pale = Rgb(206, 206, 200), White = Rgb(232, 230, 222), Duct = Rgb(176, 180, 182), Frame = Rgb(58, 66, 78);
    static readonly Vector4 Maple = Rgb(214, 168, 112), Beech = Rgb(204, 150, 92), Sprinkler = Rgb(158, 34, 30), BallRed = Rgb(196, 46, 34), Rubber = Rgb(92, 98, 108);
    static Vector4 Team(int side) => side > 0 ? Navy : Red;

    readonly Model m = new();
    readonly Atlas print;
    readonly Letters letters;

    /// <summary>A place on a wall: to the right, up and out of it, as seen by who looks at it.</summary>
    readonly record struct Wall(Vector3 O, Vector3 R, Vector3 N)
    {
        public Vector3 At(float r, float u, float n) => O + R * r + new Vector3(0f, u, 0f) + N * n;
    }

    Hall(Atlas print, Letters letters) { this.print = print; this.letters = letters; }

    public static Model Build(Atlas print, Letters letters)
    {
        var hall = new Hall(print, letters);
        hall.Floors();
        foreach (int side in new[] { 1, -1 })
        {
            hall.SideWall(side);
            hall.EndWall(side);
            hall.LongWall(side);
        }
        hall.Ceiling();
        hall.Around();
        hall.Arena();
        return hall.m;
    }

    // ---- shorthand ----

    void Use(Mat mat, Vector4 tint, Chart chart = null, float split = 1.4f) { m.Mat = mat; m.Tint = tint; m.Chart = chart; m.Split = split; m.LetsLightBy = false; }
    static Vector4 Vary(Vector4 c, int seed, int which, float by) => Dim(c, 1f + (Random(seed, which) - 0.5f) * 2f * by);
    const Side Stuck = Side.All & ~Side.Back;    // for what is fixed to a wall

    void On(Wall w, float r0, float u0, float n0, float r1, float u1, float n1, float bevel = 0f, Side sides = Stuck)
    {
        Vector3 a = w.At(r0, u0, n0), b = w.At(r1, u1, n1);
        m.Oriented((a + b) / 2f, w.R, Vector3.UnitY, w.N, new Vector3(MathF.Abs(r1 - r0), MathF.Abs(u1 - u0), MathF.Abs(n1 - n0)) / 2f, bevel, sides);
    }

    /// <summary>A piece of flat wall.</summary>
    void Panel(Wall w, float r0, float u0, float r1, float u1, float n = 0f) => m.Flat(w.At(r0, u0, n), w.At(r0, u1, n), w.At(r1, u1, n), w.At(r1, u0, n), w.N);

    void Print(Wall w, string name, float r, float u, float width, float n, float turn = 0f, Mat mat = Mat.Print)
    {
        m.Mat = mat;
        float height = width / print.Aspect(name);
        Vector3 right = w.R * MathF.Cos(turn) + Vector3.UnitY * MathF.Sin(turn), up = Vector3.UnitY * MathF.Cos(turn) - w.R * MathF.Sin(turn);
        m.Picture(w.At(r, u, n) - right * width / 2f - up * height / 2f, right * width, up * height, print[name]);
    }

    /// <summary>A flat sign with an edge.</summary>
    void Sign(Wall w, string name, float r, float u, float width, float thick = 0.015f, float turn = 0f, float n = 0f)
    {
        float height = width / print.Aspect(name);
        var was = m.Tint;
        m.Mat = Mat.Paint; m.Tint = Dim(White, 0.8f);
        Vector3 right = w.R * MathF.Cos(turn) + Vector3.UnitY * MathF.Sin(turn), up = Vector3.UnitY * MathF.Cos(turn) - w.R * MathF.Sin(turn);
        m.Oriented(w.At(r, u, n + thick / 2f), right, up, w.N, new Vector3(width / 2f, height / 2f, thick / 2f), 0f, Side.All & ~(Side.Back | Side.Front));
        m.Tint = was;
        Print(w, name, r, u, width, n + thick, turn);
    }

    // ---- floors ----

    void Floors()
    {
        Use(Mat.Floor, Vector4.One, m.NewChart("court", new Vector3(-HW, Floor, -HL), new Vector3(0f, 0f, 2f * HL), new Vector3(2f * HW, 0f, 0f), Vector3.UnitY, 12f));
        m.Flat(new(-HW, Floor, -HL), new(-HW, Floor, HL), new(HW, Floor, HL), new(HW, Floor, -HL), Vector3.UnitY);
        foreach (int side in new[] { 1, -1 })
        {
            float x0 = side * (HW + 0.2f), x1 = side * HX;
            Use(Mat.Rubber, Rubber, m.NewChart("around " + side, new Vector3(MathF.Min(x0, x1), Under, -HL - 0.2f), new Vector3(0f, 0f, 2f * HL + 0.4f), new Vector3(MathF.Abs(x1 - x0), 0f, 0f), Vector3.UnitY, 8f));
            m.Flat(new(x0, Under, -HL - 0.2f), new(x0, Under, HL + 0.2f), new(x1, Under, HL + 0.2f), new(x1, Under, -HL - 0.2f), Vector3.UnitY);
        }
    }

    // ---- the low walls along the court ----

    void SideWall(int side)
    {
        // Seen from the court, "right" is towards the red end on the +x side.
        var w = new Wall(new Vector3(side * HW, 0f, 0f), new Vector3(0f, 0f, -side), new Vector3(-side, 0f, 0f));
        Vector3 inwards = w.N;
        var face = m.NewChart("side wall " + side, w.At(-HL, 0f, 0f), w.R * 2f * HL, new Vector3(0f, 1.34f, 0f), inwards, 14f);

        // The yellow kick board of the arena, which has been kicked.
        const int boards = 38;
        for (int i = 0; i < boards; i++)
        {
            float r0 = -HL + i * 2f * HL / boards, r1 = r0 + 2f * HL / boards;
            Use(Mat.Paint, Vary(Gold, i, 21 + side, 0.05f), face);
            On(w, r0 + 0.002f, 0f, -0.12f, r1 - 0.002f, 0.2f, 0f, 0.006f);
        }
        // Behind the pads
        Use(Mat.Paint, Dark, face);
        Panel(w, -HL, 0.18f, HL, WallY, -0.11f);
        const int pads = 72;
        float width = 2f * HL / pads;
        for (int i = 0; i < pads; i++)
        {
            float r = -HL + i * width, z = w.At(r + width / 2f, 0f, 0f).Z;
            Use(Mat.Vinyl, Vary(Team(z > 0f ? 1 : -1), i, 31 + side, 0.06f), face);
            Pad(w, r + 0.007f, 0.212f, r + width - 0.007f, WallY - 0.008f, 0.11f, i * 7 + side);
        }
        // The rail on top, and the outside
        Use(Mat.Vinyl, Dark, m.NewChart("rail " + side, w.At(-HL, WallY + 0.07f, -0.3f), w.R * 2f * HL, inwards * 0.34f, Vector3.UnitY, 10f));
        On(w, -HL, WallY - 0.01f, -0.28f, HL, WallY + 0.07f, 0.02f, 0.022f, Side.All & ~(Side.Bottom | Side.Left | Side.Right));
        var outside = new Wall(new Vector3(side * (HW + 0.26f), 0f, 0f), -w.R, -inwards);
        Use(Mat.Paint, Slate, m.NewChart("side wall outside " + side, outside.At(-HL, 0f, 0f), outside.R * 2f * HL, new Vector3(0f, 1.3f, 0f), outside.N, 8f));
        Panel(outside, -HL, 0f, HL, WallY);
        for (int i = 0; i <= 38; i++)
        {
            Use(Mat.Paint, Steel);
            float r = -HL + i * 2f * HL / 38f;
            On(outside, r - 0.03f, 0f, 0f, r + 0.03f, WallY - 0.02f, 0.05f, 0f, Side.All & ~(Side.Back | Side.Bottom));
        }

        // Posts, a rope along the top and bottom, and the net
        const int posts = 16;
        float net = -NetBack;
        for (int i = 0; i <= posts; i++)
        {
            float r = -HL + i * 2f * HL / posts;
            Use(Mat.Paint, Steel);
            m.Rod(w.At(r, WallY + 0.06f, net), w.At(r, NetY, net), 0.034f, 8);
            m.Lathe(w.At(r, WallY + 0.07f, net), Vector3.UnitY, [new(0.075f, 0f), new(0.075f, 0.012f), new(0.05f, 0.014f), new(0.046f, 0.07f), new(0.034f, 0.08f)], 8);
            Use(Mat.Paint, Dark);
            m.Lathe(w.At(r, NetY, net), Vector3.UnitY, [new(0.04f, -0.02f), new(0.04f, 0.03f), new(0.025f, 0.05f), new(0f, 0.055f)], 8);
        }
        Use(Mat.Net, Rgb(226, 226, 220));
        for (int i = 0; i < posts; i++)
        {
            float r0 = -HL + i * 2f * HL / posts, length = 2f * HL / posts;
            const int across = 6;
            for (int k = 0; k < across; k++)
            {
                float t0 = k / (float)across, t1 = (k + 1f) / across;
                Vector3 P(float t, bool top) => w.At(r0 + length * t, top ? NetY - 0.02f - 0.05f * 4f * t * (1f - t) : WallY + 0.12f, net);
                Corner C(float t, bool top) => new(P(t, top), inwards, new Vector2(r0 + length * t, top ? NetY : WallY + 0.12f));
                m.Quad(C(t0, false), C(t1, false), C(t1, true), C(t0, true), inwards);
            }
        }
        // Tape where a pad has torn, about the pad's colour
        foreach (var (r, u, turn) in side > 0 ? new[] { (-31.2f, 0.62f, 0.3f), (12.9f, 0.88f, -0.12f), (13.06f, 0.8f, 0.42f) } : new[] { (24.4f, 0.55f, -0.4f), (-6.1f, 0.94f, 0.08f) })
        {
            var c = Team(w.At(r, 0f, 0f).Z > 0f ? 1 : -1);
            Use(Mat.Print, new Vector4(0.05f + c.X * 1.7f, 0.05f + c.Y * 1.7f, 0.05f + c.Z * 1.7f, c.W), face);
            Print(w, "tape", r, u, 0.3f, 0.003f, turn);
        }
    }

    /// <summary>A vinyl pad on a wall: a flat front, edges that roll away.</summary>
    void Pad(Wall w, float r0, float u0, float r1, float u1, float depth, int seed)
    {
        // Rings from the wall outwards to the flat front.
        const float roll = 0.045f;
        float puff = 0.004f + 0.006f * Random(seed, 3);
        Span<(float inset, float n, float outwards)> ring = [(0f, -depth, 1f), (0.002f, -roll * 0.9f, 1f), (roll * 0.32f, -roll * 0.3f, 0.62f), (roll, -puff, 0.16f), (roll * 3.2f, 0f, 0f)];
        Corner Make(int k, int corner)
        {
            var (inset, n, outwards) = (0f, 0f, 0f);
            switch (k) { case 0: (inset, n, outwards) = (0f, -depth, 1f); break; case 1: (inset, n, outwards) = (0.002f, -roll * 0.9f, 1f); break; case 2: (inset, n, outwards) = (roll * 0.32f, -roll * 0.3f, 0.62f); break; case 3: (inset, n, outwards) = (roll, -puff, 0.16f); break; default: (inset, n, outwards) = (roll * 3.2f, 0f, 0f); break; }
            float sr = corner is 1 or 2 ? 1f : -1f, su = corner is 2 or 3 ? 1f : -1f;
            float r = sr > 0f ? r1 - inset : r0 + inset, u = su > 0f ? u1 - inset : u0 + inset;
            var p = w.At(r, u, n);
            return new Corner(p, default, new Vector2((r + seed * 0.37f) / Tile[Mat.Vinyl], u / Tile[Mat.Vinyl])) with { N = new Vector3(sr, su, outwards) };
        }
        for (int k = 0; k < 4; k++)
        for (int e = 0; e < 4; e++)
        {
            // Each edge faces its own way: the corners are where two of them meet.
            var way = e switch { 0 => new Vector3(0f, -1f, 0f), 1 => w.R, 2 => new Vector3(0f, 1f, 0f), _ => -w.R };
            Corner Edge(int kk, int corner) { var c = Make(kk, corner); float o = c.N.Z; return c with { N = Vector3.Normalize(way * o + w.N * MathF.Sqrt(MathF.Max(0f, 1f - o * o)) + w.N * 1e-4f) }; }
            m.Quad(Edge(k, e), Edge(k, (e + 1) % 4), Edge(k + 1, (e + 1) % 4), Edge(k + 1, e), way + w.N);
        }
        // The front swells a little: it catches the light differently from edge to edge.
        const int nr = 4, nu = 3; const float swell = 0.11f; float edge = roll * 3.2f, sag = (Random(seed, 9) - 0.5f) * 0.05f;
        Corner Front(int i, int j)
        {
            float s = i / (float)nr, t = j / (float)nu, r = r0 + edge + (r1 - r0 - 2f * edge) * s, u = u0 + edge + (u1 - u0 - 2f * edge) * t;
            return new Corner(w.At(r, u, 0f), Vector3.Normalize(w.N + w.R * ((s - 0.5f) * 2f * swell + sag) + Vector3.UnitY * ((t - 0.5f) * 2f * swell - 0.02f)), new Vector2((r + seed * 0.37f) / Tile[Mat.Vinyl], u / Tile[Mat.Vinyl]));
        }
        for (int i = 0; i < nr; i++) for (int j = 0; j < nu; j++) m.Quad(Front(i, j), Front(i + 1, j), Front(i + 1, j + 1), Front(i, j + 1), w.N);
    }

    // ---- the walls behind the goals ----

    void EndWall(int side)
    {
        const float doorR = 9.4f, doorHalf = 1.3f, barsR = 15.9f, barsHalf = 1.9f;
        // Its bare face is behind the pads, whose front is where the court ends.
        var w = new Wall(new Vector3(0f, 0f, side * (HL + 0.12f)), new Vector3(side, 0f, 0f), new Vector3(0f, 0f, -side));
        var bare = m.NewChart("end wall " + side, w.At(-HX, 0f, 0f), w.R * 2f * HX, new Vector3(0f, Gallery, 0f), w.N, 12f);
        void Band(Vector4 color, float u0, float u1) { Use(Mat.Block, color, bare); Panel(w, -HX, u0, HX, u1); }
        Band(Slate, 0f, 2.2f); Band(Team(side), 2.2f, 2.6f); Band(Cream, 2.6f, 2.8f); Band(Gold, 2.8f, 3f); Band(Cream, 3f, Gallery);

        // Kick board, pads
        var face = m.NewChart("end pads " + side, w.At(-HW, 0f, 0.12f), w.R * 2f * HW, new Vector3(0f, PadsY + 0.06f, 0f), w.N, 14f);
        Use(Mat.Paint, Gold, face);
        foreach (var (r0, r1) in new[] { (-HW, -doorR - doorHalf), (-doorR + doorHalf, doorR - doorHalf), (doorR + doorHalf, HW) }) On(w, r0, 0f, 0f, r1, 0.2f, 0.12f, 0.006f);
        const int pads = 49;     // odd: one in the middle
        float width = 2f * HW / pads;
        bool Free(float r, float half) => (MathF.Abs(MathF.Abs(r) - doorR) > doorHalf + half - 0.05f) && (MathF.Abs(MathF.Abs(r) - barsR) > barsHalf + half - 0.05f) && !(side > 0 && r > 18.6f - half && r < 21.4f + half);
        for (int i = 0; i < pads; i++)
        {
            float r = -HW + i * width;
            if (!Free(r + width / 2f, width / 2f)) continue;
            Use(Mat.Vinyl, Vary(Team(side), i, 51 + side, 0.05f), face);
            Pad(w with { O = w.O + w.N * 0.12f }, r + 0.006f, 0.212f, r + width - 0.006f, PadsY, 0.12f, i * 5 + side);
        }
        // One letter to a pad, behind the goal
        const string word = "DODGEBALL"; const float high = 1.16f;
        for (int i = 0; i < word.Length; i++)
        {
            string letter = word[i].ToString();
            float wide = high * letters.Aspect(letter), middle = (i - word.Length / 2) * width;
            foreach (var (tint, edge, n) in new[] { (Gold, 0.16f, 0.1225f), (White, 0.4f, 0.1235f) })
            {
                Use(Mat.Stencil, tint with { W = edge }, face);
                m.Picture(w.At(middle - wide / 2f, 1.12f - high / 2f, n), w.R * wide, new Vector3(0f, high, 0f), letters[letter]);
            }
        }

        foreach (int end in new[] { 1, -1 })
        {
            Door(w, end * doorR, doorHalf);
            Bars(w, end * barsR, barsHalf - 0.1f, 14, 3.1f);
        }
        Basket(w, side);
        Smalls(w, side);
        Balcony(w, side);
    }

    void Door(Wall w, float r, float half)
    {
        const float top = 2.13f, frame = 0.12f;
        Use(Mat.Paint, Dark);
        On(w, r - half, Floor, 0f, r - half + frame, top + frame, 0.1f, 0.006f); On(w, r + half - frame, Floor, 0f, r + half, top + frame, 0.1f, 0.006f);
        On(w, r - half + frame, top, 0f, r + half - frame, top + frame, 0.1f, 0.006f);
        foreach (int hand in new[] { 1, -1 })
        {
            float near = r + hand * 0.004f, far = r + hand * (half - frame - 0.004f), a = MathF.Min(near, far), b = MathF.Max(near, far), mid = (a + b) / 2f;
            Use(Mat.Paint, Vary(Slate, (int)(r * 10f), hand + 4, 0.03f), null, 0.6f);
            On(w, a, Floor + 0.01f, 0f, b, top - 0.004f, 0.045f, 0.004f);
            // Kick plate, window in its frame, push bar, closer, hinges
            Use(Mat.Paint, Rgb(170, 174, 178, 1.6f));
            On(w, a + 0.04f, Floor + 0.03f, 0.045f, b - 0.04f, Floor + 0.32f, 0.048f);
            Use(Mat.Paint, Dark);
            float wr = mid + hand * -0.2f;
            On(w, wr - 0.13f, 1.32f, 0.045f, wr + 0.13f, 1.92f, 0.058f, 0.005f);
            Use(Mat.Glow, Rgb(112, 120, 112));
            Panel(w, wr - 0.095f, 1.355f, wr + 0.095f, 1.885f, 0.0595f);
            Use(Mat.Paint, Rgb(186, 190, 194, 1.7f));
            On(w, a + 0.08f, 0.985f, 0.045f, a + 0.16f, 1.075f, 0.1f, 0.008f); On(w, b - 0.16f, 0.985f, 0.045f, b - 0.08f, 1.075f, 0.1f, 0.008f);
            m.Rod(w.At(a + 0.1f, 1.03f, 0.105f), w.At(b - 0.1f, 1.03f, 0.105f), 0.016f, 8, true);
            On(w, far - hand * 0.42f, top - 0.1f, 0.045f, far - hand * 0.12f, top - 0.04f, 0.1f, 0.006f);
            m.Beam(w.At(far - hand * 0.4f, top - 0.03f, 0.1f), w.At(far - hand * 0.62f, top + 0.03f, 0.11f), 0.02f, 0.008f);
            foreach (float u in new[] { 0.3f, 1.1f, 1.9f }) m.Rod(w.At(far - hand * 0.0f, u - 0.05f, 0.05f), w.At(far, u + 0.05f, 0.05f), 0.011f, 6, true);
        }
        // Lit sign over it
        Use(Mat.Paint, Pale);
        On(w, r - 0.24f, 3.14f, 0f, r + 0.24f, 3.4f, 0.07f, 0.008f);
        Use(Mat.Print, Dim(Vector4.One, 1f) with { W = 0f });
        Print(w, "exit", r, 3.27f, 0.45f, 0.0715f);
    }

    /// <summary>Wall bars: uprights, and round rungs worn pale in the middle.</summary>
    void Bars(Wall w, float r, float half, int rungs, float height)
    {
        for (int i = 0; i <= 3; i++)
        {
            float x = r - half + i * 2f * half / 3f;
            Use(Mat.Timber, Vary(Dim(Beech, 0.82f), i, (int)(r * 7f), 0.06f));
            On(w, x - 0.022f, Floor, 0.03f, x + 0.022f, height, 0.15f, 0.005f, Side.All);
            Use(Mat.Paint, Dark);
            foreach (float u in new[] { 0.35f, height - 0.3f }) On(w, x - 0.05f, u - 0.02f, 0f, x + 0.05f, u + 0.02f, 0.035f);
        }
        for (int i = 0; i < rungs; i++)
        {
            float u = 0.24f + i * (height - 0.42f) / (rungs - 1);
            float outwards = i >= rungs - 2 ? 0.17f : 0.115f;
            Use(Mat.Timber, Vary(Beech, i, (int)(r * 3f) + 9, 0.08f), null, 0.65f);
            m.Rod(w.At(r - half - 0.02f, u, outwards), w.At(r + half + 0.02f, u, outwards), 0.02f, 8);
        }
    }

    void Basket(Wall w, int side)
    {
        const float low = 2.95f, high = 4.02f, half = 0.915f, out0 = 1.3f;
        Use(Mat.Paint, Steel);
        foreach (int hand in new[] { 1, -1 })
        {
            m.Beam(w.At(hand * 0.52f, 3.28f, 0f), w.At(hand * 0.52f, 3.28f, out0), 0.06f, 0.06f, 0.006f);
            m.Beam(w.At(hand * 0.52f, 2.5f, 0.03f), w.At(hand * 0.52f, 3.24f, out0 - 0.06f), 0.045f, 0.045f, 0.004f);
            m.Beam(w.At(hand * 0.52f, 3.9f, out0), w.At(hand * 0.52f, 3.0f, out0), 0.05f, 0.05f, 0.004f);
            On(w, hand * 0.52f - 0.09f, 2.38f, 0f, hand * 0.52f + 0.09f, 2.62f, 0.015f); On(w, hand * 0.52f - 0.09f, 3.17f, 0f, hand * 0.52f + 0.09f, 3.4f, 0.015f);
        }
        m.Beam(w.At(-0.52f, 3.28f, 0.7f), w.At(0.52f, 3.28f, 0.7f), 0.05f, 0.05f);
        m.Beam(w.At(-0.52f, 3.28f, 0.1f), w.At(0.52f, 3.28f, 1.24f), 0.03f, 0.03f);
        m.Beam(w.At(-0.52f, 3.88f, out0), w.At(0.52f, 3.88f, out0), 0.05f, 0.05f); m.Beam(w.At(-0.52f, 3.02f, out0), w.At(0.52f, 3.02f, out0), 0.05f, 0.05f);
        // The board
        Use(Mat.Paint, White);
        On(w, -half, low, out0 + 0.03f, half, high, out0 + 0.065f, 0f, Side.All & ~Side.Front);
        Use(Mat.Print, Vector4.One, null, 0.5f);
        m.Picture(w.At(-half, low, out0 + 0.066f), w.R * 2f * half, new Vector3(0f, high - low, 0f), print["backboard"]);
        Use(Mat.Vinyl, Navy); On(w, -half - 0.02f, low - 0.03f, out0 + 0.02f, half + 0.02f, low + 0.025f, out0 + 0.085f, 0.012f, Side.All);
        // Rim, its plate, and the net
        Vector3 rim = w.At(0f, low + 0.13f, out0 + 0.066f + 0.38f);
        var orange = Rgb(206, 74, 30);
        Use(Mat.Paint, orange);
        On(w, -0.11f, low + 0.04f, out0 + 0.066f, 0.11f, low + 0.2f, out0 + 0.078f, 0.004f);
        foreach (int hand in new[] { 1, -1 }) m.Beam(w.At(hand * 0.08f, low + 0.12f, out0 + 0.07f), w.At(hand * 0.1f, low + 0.128f, out0 + 0.07f + 0.18f), 0.014f, 0.05f);
        var ring = new Vector3[28];
        for (int i = 0; i < ring.Length; i++) { float a = MathF.Tau * i / ring.Length; ring[i] = rim + w.R * MathF.Cos(a) * 0.235f + w.N * MathF.Sin(a) * 0.235f; }
        m.Tube(ring, 0.0095f, 6, true);
        Use(Mat.Paint, White, null, 0f);
        const int cords = 12;
        Vector3 On3(float at, int level)
        {
            float a = MathF.Tau * at / cords, radius = level switch { 0 => 0.228f, 1 => 0.2f, 2 => 0.165f, 3 => 0.142f, _ => 0.138f };
            // Hangs askew a little.
            return rim + w.R * (MathF.Cos(a) * radius + 0.012f * level) + w.N * (MathF.Sin(a) * radius) - new Vector3(0f, 0.012f + level * 0.105f, 0f);
        }
        for (int i = 0; i < cords; i++) for (int level = 0; level < 4; level++)
        {
            float shift = level % 2 * 0.5f;
            m.Rod(On3(i + shift, level), On3(i + shift + 0.5f, level + 1), 0.005f, 4); m.Rod(On3(i + shift, level), On3(i + shift - 0.5f, level + 1), 0.005f, 4);
        }
    }

    /// <summary>What hangs on the end walls. Not the same on both.</summary>
    void Smalls(Wall w, int side)
    {
        Use(Mat.Print, Vector4.One);
        if (side > 0)
        {
            // A notice board where three pads would be, and the rules beside a door
            Use(Mat.Timber, Dim(Beech, 0.7f));
            On(w, 18.7f, 0.72f, 0f, 21.3f, 0.78f, 0.05f, 0.005f); On(w, 18.7f, 2.3f, 0f, 21.3f, 2.36f, 0.05f, 0.005f);
            On(w, 18.7f, 0.78f, 0f, 18.76f, 2.3f, 0.05f, 0.005f); On(w, 21.24f, 0.78f, 0f, 21.3f, 2.3f, 0.05f, 0.005f);
            Use(Mat.Print, Vector4.One, null, 0.7f);
            m.Picture(w.At(18.76f, 0.78f, 0.02f), w.R * 2.48f, new Vector3(0f, 1.52f, 0f), print["notices"]);
            Use(Mat.Print, Vector4.One); Sign(w, "rules", -12.35f, 2.95f, 0.62f);
            Use(Mat.Print, Vector4.One); Sign(w, "skates", 6.55f, 3.1f, 0.9f);
            Use(Mat.Print, Vector4.One); Sign(w, "lockers", 9.4f, 2.56f, 0.8f);
        }
        else
        {
            Use(Mat.Print, Vector4.One); Sign(w, "skates", -6.7f, 3.12f, 0.9f, 0.015f, 0.012f);
            Use(Mat.Print, Vector4.One); Print(w, "tryouts", 12.3f, 3.0f, 0.66f, 0.004f, -0.03f);
            Use(Mat.Print, Vector4.One); Sign(w, "tally", -12.5f, 2.95f, 1.1f, 0.03f);
            Use(Mat.Print, Vector4.One); Sign(w, "equipment", -9.4f, 2.56f, 0.8f);
        }
        // An extinguisher in the wall-bar bay's corner, with its sign, a bell and a switch
        float r = side * 7.45f + side * 0.0f;
        Clock(w, side > 0 ? 12.4f : -20.6f, 3.2f, 0.28f);
        Use(Mat.Paint, Sprinkler);
        m.Lathe(w.At(side * -7.3f, 3.2f, 0f), w.N, [new(0.13f, 0f), new(0.13f, 0.03f), new(0.115f, 0.055f), new(0.05f, 0.07f), new(0f, 0.072f)], 20);
        Use(Mat.Print, Vector4.One); Sign(w, "fire", side * 13.42f, 2.42f, 0.24f);
        Extinguisher(w, side * 13.42f, 1.35f);
        Use(Mat.Print, Vector4.One); Sign(w, "switch", side * 11.2f, 1.3f, 0.12f, 0.02f);
        // A ventilation grille and the pipe that goes up beside it
        Use(Mat.Print, Vector4.One);
        foreach (float g in new[] { -27.6f, 27.6f }) Sign(w, "grille", g, 2.7f + 0.0f, 0.7f, 0.03f);
        Use(Mat.Paint, Pale);
        Pipe(0.022f, w.At(side * 11.2f, 1.36f, 0.03f), w.At(side * 11.2f, 3.6f, 0.03f), w.At(side * 11.2f, Gallery, 0.03f));
        _ = r;
    }

    void Extinguisher(Wall w, float r, float u)
    {
        Use(Mat.Paint, Rgb(178, 26, 22, 1.7f), null, 0.4f);
        m.Lathe(w.At(r, u - 0.25f, 0.1f), Vector3.UnitY, [new(0f, 0f), new(0.065f, 0f), new(0.075f, 0.012f), new(0.075f, 0.36f), new(0.06f, 0.42f), new(0.025f, 0.45f), new(0.022f, 0.48f)], 14);
        Use(Mat.Paint, Dark);
        m.Beam(w.At(r - 0.01f, u + 0.26f, 0.1f), w.At(r + 0.12f, u + 0.3f, 0.1f), 0.02f, 0.02f); m.Beam(w.At(r - 0.03f, u + 0.24f, 0.1f), w.At(r + 0.03f, u + 0.24f, 0.1f), 0.04f, 0.05f);
        m.Tube([w.At(r - 0.03f, u + 0.24f, 0.1f), w.At(r - 0.11f, u + 0.2f, 0.11f), w.At(r - 0.1f, u, 0.12f), w.At(r - 0.085f, u - 0.14f, 0.12f)], 0.012f, 6);
        On(w, r - 0.03f, u - 0.05f, 0f, r + 0.03f, u + 0.15f, 0.03f);
    }

    void Clock(Wall w, float r, float u, float radius)
    {
        Use(Mat.Paint, Dark);
        m.Lathe(w.At(r, u, 0f), w.N, [new(radius + 0.03f, 0f), new(radius + 0.03f, 0.045f), new(radius + 0.018f, 0.06f), new(radius, 0.062f), new(radius - 0.004f, 0.045f)], 32);
        Use(Mat.Print, Vector4.One, null, 0f);
        var uv = print["clock"]; Vector2 mid = new((uv.X + uv.Z) / 2f, (uv.Y + uv.W) / 2f), size = new((uv.Z - uv.X) / 2f, (uv.W - uv.Y) / 2f);
        const int sides = 32;
        Corner Rim(int k) { float a = MathF.Tau * k / sides; return new(w.At(r + MathF.Cos(a) * radius, u + MathF.Sin(a) * radius, 0.046f), w.N, mid + new Vector2(MathF.Cos(a), MathF.Sin(a)) * size); }
        for (int k = 0; k < sides; k++) m.Three(new(w.At(r, u, 0.046f), w.N, mid), Rim(k), Rim(k + 1), w.N);
        // The cage that keeps balls off it. The hands are put in by the mod: they show the time.
        Use(Mat.Paint, Rgb(170, 172, 172));
        foreach (int i in new[] { -2, -1, 0, 1, 2 })
        {
            float reach = radius + 0.06f, x = i * reach * 0.42f, h = MathF.Sqrt(reach * reach - x * x);
            var up = new List<Vector3>(); var across = new List<Vector3>();
            for (int k = 0; k <= 8; k++) { float t = -1f + k / 4f, bulge = 0.075f + 0.05f * (1f - t * t); up.Add(w.At(r + x, u + h * t, k is 0 or 8 ? 0.01f : bulge)); across.Add(w.At(r + h * t, u + x, k is 0 or 8 ? 0.01f : bulge + 0.006f)); }
            m.Tube(up, 0.0035f, 4); m.Tube(across, 0.0035f, 4);
        }
        Clocks.Add((w.At(r, u, 0.05f), w.R, w.N, radius));
    }

    public static readonly List<(Vector3 at, Vector3 right, Vector3 outwards, float radius)> Clocks = new();

    /// <summary>A pipe with bends.</summary>
    void Pipe(float radius, params Vector3[] corners)
    {
        var path = new List<Vector3> { corners[0] };
        for (int i = 1; i + 1 < corners.Length; i++)
        {
            Vector3 before = Vector3.Normalize(corners[i - 1] - corners[i]), after = Vector3.Normalize(corners[i + 1] - corners[i]);
            float bend = radius * 3f;
            for (int k = 0; k <= 4; k++) { float t = k / 4f; path.Add(corners[i] + before * bend * (1f - t) * (1f - t) + after * bend * t * t); }
        }
        path.Add(corners[^1]);
        m.Tube(path, radius, 8);
    }

    // ---- the gallery on top of the end walls ----

    void Balcony(Wall w, int side)
    {
        float depth = HZ - (HL + 0.12f);
        // Its edge: a steel channel, painted
        Use(Mat.Paint, Team(side), null, 2.2f);
        On(w, -HX, Gallery, -0.4f, HX, Gallery + 0.2f, 0.14f, 0.01f, Side.All & ~(Side.Back | Side.Left | Side.Right));
        Use(Mat.Paint, Dark, null, 2.2f);
        On(w, -HX, Gallery - 0.05f, 0f, HX, Gallery, 0.08f, 0f, Side.Bottom | Side.Front);
        Use(Mat.Rubber, Dim(Rubber, 0.8f), m.NewChart("gallery " + side, w.At(-HX, Gallery + 0.2f, -depth), w.R * 2f * HX, w.N * depth, Vector3.UnitY, 6f));
        m.Flat(w.At(-HX, Gallery + 0.2f, -depth), w.At(-HX, Gallery + 0.2f, 0f), w.At(HX, Gallery + 0.2f, 0f), w.At(HX, Gallery + 0.2f, -depth), Vector3.UnitY);

        // Railing
        float foot = Gallery + 0.2f, top = Gallery + 1.2f;
        const int posts = 32;
        for (int i = 0; i <= posts; i++)
        {
            float r = -HX + 0.06f + i * (2f * HX - 0.12f) / posts;
            Use(Mat.Paint, Steel);
            m.Beam(w.At(r, foot, 0f), w.At(r, top, 0f), 0.05f, 0.05f, 0.005f);
            On(w, r - 0.07f, foot, -0.07f, r + 0.07f, foot + 0.012f, 0.07f, 0f, Side.All & ~Side.Bottom);
        }
        Use(Mat.Paint, Gold, null, 2.2f); m.Rod(w.At(-HX, top, 0f), w.At(HX, top, 0f), 0.032f, 10);
        Use(Mat.Paint, Steel, null, 2.2f);
        foreach (float u in new[] { 0.1f, 0.52f }) m.Rod(w.At(-HX, foot + u, 0f), w.At(HX, foot + u, 0f), 0.017f, 6);
        // Bars between them
        Use(Mat.Bars, Steel, null, 2f);
        {
            Corner C(float r, float u) => new(w.At(r, u, 0f), w.N, new Vector2(r, u - foot));
            m.Quad(C(-HX, foot + 0.1f), C(HX, foot + 0.1f), C(HX, top - 0.03f), C(-HX, top - 0.03f), w.N);
        }

        // Paper that people painted for the match, taped to the railing
        void Paper(string name, float r, float u, float width, float turn)
        {
            var uv = print[name]; float height = width / print.Aspect(name);
            Use(Mat.Print, Vector4.One, null, 0f);
            const int nx = 12, ny = 3;
            Corner P(int i, int j)
            {
                float s = i / (float)nx, t = j / (float)ny;
                // Held at the top, loose below
                float n = 0.045f + (1f - t) * (0.02f + 0.035f * MathF.Sin(s * 9f + r)) + 0.01f * MathF.Sin(s * 23f);
                float x = (s - 0.5f) * width, y = (t - 0.5f) * height - (t > 0.9f ? 0.02f * MathF.Pow(MathF.Sin(s * MathF.PI * 4f), 2f) : 0f);
                var p = w.At(r + x * MathF.Cos(turn) - y * MathF.Sin(turn), u + x * MathF.Sin(turn) + y * MathF.Cos(turn), n);
                float slope = (1f - t) * 0.035f * 9f * MathF.Cos(s * 9f + r) / width;
                return new(p, Vector3.Normalize(w.N - w.R * slope), new(uv.X + (uv.Z - uv.X) * s, uv.Y + (uv.W - uv.Y) * t));
            }
            for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) m.Quad(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), w.N);
            Use(Mat.Print, Vector4.One);
            foreach (float s in new[] { -0.48f, -0.16f, 0.17f, 0.48f }) Print(w, "tape", r + s * width, u + height / 2f + s * width * MathF.Sin(turn) - 0.02f, 0.13f, 0.062f, 1.4f + s * 0.4f);
        }
        if (side > 0) { Paper("paper1", -8.3f, 4.42f, 3.7f, 0.012f); }
        else { Paper("paper2", 6.9f, 4.4f, 3.7f, -0.02f); Paper("paper3", -13.4f, 4.41f, 3.5f, 0.01f); }

        // The wall behind it: painted dark to shoulder height, two lines, cream above
        var back = new Wall(new Vector3(0f, 0f, side * HZ), w.R, w.N);
        var chart = m.NewChart("upper end wall " + side, back.At(-HX, Gallery, 0f), back.R * 2f * HX, new Vector3(0f, Roof - Gallery, 0f), back.N, 9f);
        void Band(Vector4 color, float u0, float u1) { Use(Mat.Block, color, chart); Panel(back, -HX, u0, HX, u1); }
        Band(Slate, Gallery, 5.4f); Band(Team(side), 5.4f, 5.8f); Band(Cream, 5.8f, 6f); Band(Gold, 6f, 6.2f); Band(Cream, 6.2f, Roof);
        // Up there: doors to the stairs, folding chairs, a bin
        GalleryThings(back, side);
        if (side > 0)
        {
            float wide = 25f, high = wide / letters.Aspect("five");
            Use(Mat.Lettering, Navy with { W = 0.42f }, chart);
            m.Picture(back.At(-wide / 2f, 9.75f - high / 2f, 0.004f), back.R * wide, new Vector3(0f, high, 0f), letters["five"]);
            Hang(back, "banner6", -15.3f, 8.9f); Hang(back, "banner1", 15.3f, 8.9f);
        }
        else
        {
            foreach (var (name, r) in new[] { ("banner1", -13.6f), ("banner2", -10.9f), ("banner3", -8.2f), ("banner4", 6.1f), ("banner5", 8.8f), ("banner6", 11.5f) }) Hang(back, name, r, 9.75f);
        }
    }

    /// <summary>A felt banner on a pole, two cords and a hook.</summary>
    void Hang(Wall w, string name, float r, float top)
    {
        const float half = 0.86f, high = half * 2f * 416f / 240f, shoulder = 1f - 349f / 416f - 0.02f;
        var uv = print[name];
        Use(Mat.Cloth, Vector4.One, null, 0f);
        float phase = r * 1.7f;
        Vector3 Place(float s, float t) => w.At(r + (s - 0.5f) * 2f * half, top - (1f - t) * high, 0.07f + (1f - t) * 0.02f + 0.016f * (1f - t * 0.7f) * MathF.Sin(s * 11f + phase));
        Corner P(float s, float t)
        {
            float slope = 0.016f * (1f - t * 0.7f) * 11f * MathF.Cos(s * 11f + phase) / (2f * half);
            return new(Place(s, t), Vector3.Normalize(w.N - w.R * slope), new(uv.X + (uv.Z - uv.X) * s, uv.Y + (uv.W - uv.Y) * t));
        }
        const int nx = 12, ny = 4;
        float Bottom(float s) => shoulder * MathF.Abs(s - 0.5f) * 2f;
        for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++)
        {
            float s0 = i / (float)nx, s1 = (i + 1f) / nx;
            float T(float s, int k) => Bottom(s) + (1f - Bottom(s)) * k / ny;
            m.Quad(P(s0, T(s0, j)), P(s1, T(s1, j)), P(s1, T(s1, j + 1)), P(s0, T(s0, j + 1)), w.N);
        }
        Use(Mat.Timber, Dim(Beech, 0.7f)); m.Rod(w.At(r - half - 0.07f, top, 0.075f), w.At(r + half + 0.07f, top, 0.075f), 0.017f, 8, true);
        Use(Mat.Paint, White); foreach (int hand in new[] { 1, -1 }) m.Rod(w.At(r + hand * half, top + 0.01f, 0.075f), w.At(r, top + 0.42f, 0.03f), 0.004f, 4);
        Use(Mat.Paint, Steel); On(w, r - 0.015f, top + 0.39f, 0f, r + 0.015f, top + 0.44f, 0.05f);
    }

    void GalleryThings(Wall w, int side)
    {
        float foot = Gallery + 0.2f;
        var up = w with { O = w.O + new Vector3(0f, foot - Floor, 0f) };
        Door(up, side * 24.5f, 1.05f);
        // Folding chairs: some open, the rest leaning on the wall
        for (int i = 0; i < 5; i++) Chair(w.At(-6f + i * 0.62f + Random(i, 5 + side) * 0.12f, foot, 5.35f), MathF.Atan2(w.N.X, w.N.Z) + (Random(i, 8) - 0.5f) * 0.3f);
        for (int i = 0; i < 7; i++)
        {
            Use(Mat.Paint, Vary(Rgb(128, 116, 98), i, 77, 0.1f));
            float r = 17.6f + i * 0.09f;
            m.Oriented(w.At(r, foot + 0.47f, 0.2f), Vector3.Normalize(w.N * 0.97f), Vector3.UnitY, w.R, new Vector3(0.2f, 0.47f, 0.012f), 0.004f);
        }
        // Steel lockers
        for (int i = 0; i < 12; i++)
        {
            float r = (side > 0 ? -22.4f : 13.2f - 2.4f) + i * 0.38f;
            if (side < 0) r -= 10.2f + 14.3f;
            Use(Mat.Paint, Vary(Slate, i, 61 + side, 0.05f));
            On(w, r, foot, 0f, r + 0.376f, foot + 1.75f, 0.42f, 0.004f, Side.All & ~(Side.Back | Side.Bottom));
            Use(Mat.Print, Vector4.One, null, 0f); Print(w, "cooler", r + 0.188f, foot + 1.52f, 0.2f, 0.4215f);
            Use(Mat.Paint, Rgb(190, 192, 194, 1.5f)); On(w, r + 0.3f, foot + 0.95f, 0.42f, r + 0.325f, foot + 1.07f, 0.445f);
        }
    }

    void Chair(Vector3 at, float turn)
    {
        Vector3 f = new(MathF.Sin(turn), 0f, MathF.Cos(turn)), r = new(MathF.Cos(turn), 0f, -MathF.Sin(turn));
        Vector3 P(float x, float y, float z) => at + r * x + new Vector3(0f, y, 0f) + f * z;
        Use(Mat.Paint, Rgb(120, 110, 96));
        foreach (int s in new[] { 1, -1 })
        {
            m.Tube([P(s * 0.22f, 0f, 0.2f), P(s * 0.21f, 0.45f, -0.08f), P(s * 0.2f, 0.84f, -0.24f)], 0.011f, 6);
            m.Rod(P(s * 0.2f, 0f, -0.2f), P(s * 0.2f, 0.46f, 0.14f), 0.011f, 6);
        }
        m.Oriented(P(0f, 0.45f, 0.02f), r, Vector3.UnitY, f, new Vector3(0.2f, 0.012f, 0.2f), 0.006f);
        m.Oriented(P(0f, 0.75f, -0.215f), r, Vector3.Normalize(new Vector3(0f, 1f, 0f) - f * 0.4f), Vector3.Normalize(f + new Vector3(0f, 0.4f, 0f)), new Vector3(0.2f, 0.1f, 0.009f), 0.006f);
    }

    // ---- the long walls ----

    void LongWall(int side)
    {
        var w = new Wall(new Vector3(side * HX, 0f, 0f), new Vector3(0f, 0f, -side), new Vector3(-side, 0f, 0f));
        var chart = m.NewChart("long wall " + side, w.At(-HZ, 0f, 0f), w.R * 2f * HZ, new Vector3(0f, Roof, 0f), w.N, 8f);
        void Band(Vector4 color, float u0, float u1, float r0 = -HZ, float r1 = HZ) { Use(Mat.Block, color, chart); Panel(w, r0, u0, r1, u1); }
        Band(Slate, 0f, 3.6f);
        // The stripe changes colour at the middle of the court, like the pads.
        foreach (int half in new[] { 1, -1 }) { float r0 = half * side > 0 ? -HZ : 0f; Band(Team(half), 3.6f, 4f, r0, r0 + HZ); }
        Band(Cream, 4f, 4.2f); Band(Gold, 4.2f, 4.4f); Band(Cream, 4.4f, Sill); Band(Cream, Head, Roof);
        float Edge(int i, int hand) => -LampZ(i) * side + hand * WindowGap;     // to the right of a column (or left), along the wall
        var columns = Enumerable.Range(0, Rows).Select(i => -side * LampZ(i)).OrderBy(r => r).ToArray();
        for (int i = 0; i <= Rows; i++)
        {
            float r0 = i == 0 ? -HZ : columns[i - 1] - WindowGap, r1 = i == Rows ? HZ : columns[i] + WindowGap;
            if (i == 0) Band(Cream, Sill, Head, -HZ, columns[0] + WindowGap);
            else if (i == Rows) Band(Cream, Sill, Head, columns[^1] - WindowGap, HZ);
            else Band(Cream, Sill, Head, columns[i] - WindowGap, columns[i] + WindowGap);
        }
        for (int i = 0; i < Rows; i++)
        {
            float r = columns[i];
            Column(w, r);
            if (i == Rows - 1) break;
            Window(w, r + WindowGap, columns[i + 1] - WindowGap, i * 3 + side);
        }
        // The team's name on its half of the wall, between the stripe and the windows
        foreach (int half in new[] { 1, -1 })
        {
            string word = half > 0 ? "blue" : "red";
            float high = 1.15f, wide = high * letters.Aspect(word);
            foreach (int bay in new[] { half * side > 0 ? 1 : 5, half * side > 0 ? 3 : 7 })
            {
                float r = (columns[bay] + columns[bay + 1]) / 2f;
                Use(Mat.Lettering, Dim(Team(half), 1.05f) with { W = 0.38f }, chart);
                m.Picture(w.At(r - wide / 2f, 5.32f - high / 2f, 0.004f), w.R * wide, new Vector3(0f, high, 0f), letters[word]);
            }
        }
        // A cable tray under the windows, a conduit down from it, and a speaker horn at each end
        Use(Mat.Paint, Pale, null, 2.6f);
        Pipe(0.024f, w.At(-HZ + 1f, 12.4f, 0.05f), w.At(-HZ + 1f, 6.02f, 0.05f), w.At(HZ - 1f, 6.02f, 0.05f), w.At(HZ - 1f, 12.4f, 0.05f));
        // Nothing on the +x side is quite where it is on the other.
        if (side > 0) Shutter(w, 38.9f, 3.9f, 3.05f); else { Bars(w, 39.6f, 1.8f, 14, 3.1f); Bars(w, 43.3f, 1.8f, 14, 3.1f); Bars(w, 35.9f, 1.8f, 14, 3.1f); }
        if (side > 0) { Bars(w, -38.2f, 1.8f, 14, 3.1f); Bars(w, -41.9f, 1.8f, 14, 3.1f); }
        _ = Edge(0, 1);
    }

    void Column(Wall w, float r)
    {
        // Rolled steel, flanges to the hall and the wall
        const float half = 0.15f, deep = 0.36f, flange = 0.024f, web = 0.014f;
        Vector2[] outline = [new(-half, 0f), new(half, 0f), new(half, flange), new(web, flange), new(web, deep - flange), new(half, deep - flange), new(half, deep), new(-half, deep), new(-half, deep - flange), new(-web, deep - flange), new(-web, flange), new(-half, flange)];
        Use(Mat.Paint, Steel);
        m.Extrude(w.At(r, 0f, 0f), w.At(r, 12.3f, 0f), w.R, w.N, outline);
        On(w, r - 0.24f, 0f, 0f, r + 0.24f, 0.03f, 0.46f); On(w, r - 0.2f, 12.28f, 0f, r + 0.2f, 12.3f, 0.42f, 0f, Side.All);
        foreach (int hand in new[] { 1, -1 }) m.Lathe(w.At(r + hand * 0.19f, 0.03f, 0.4f), Vector3.UnitY, [new(0.018f, 0f), new(0.018f, 0.02f), new(0f, 0.022f)], 6);
        // Hazard tape at hand height, as in every gym store
    }

    void Window(Wall w, float r0, float r1, int seed)
    {
        const float outside = -0.2f;
        // The wall is thick: its inside edges
        Use(Mat.Block, Cream);
        m.Flat(w.At(r0, Sill, 0f), w.At(r0, Head, 0f), w.At(r0, Head, outside), w.At(r0, Sill, outside), w.R); m.Flat(w.At(r1, Sill, 0f), w.At(r1, Head, 0f), w.At(r1, Head, outside), w.At(r1, Sill, outside), -w.R);
        m.Flat(w.At(r0, Head, 0f), w.At(r1, Head, 0f), w.At(r1, Head, outside), w.At(r0, Head, outside), -Vector3.UnitY);
        Use(Mat.Paint, Pale); On(w, r0 - 0.08f, Sill - 0.05f, outside, r1 + 0.08f, Sill + 0.01f, 0.09f, 0.01f, Side.All & ~Side.Back);
        // Steel frame: five by three panes, the middle row opens
        Use(Mat.Paint, Frame);
        const int panes = 6;
        float low = Sill + 0.01f, wide = r1 - r0;
        On(w, r0, low, -0.14f, r0 + 0.07f, Head, -0.07f, 0.006f, Side.All); On(w, r1 - 0.07f, low, -0.14f, r1, Head, -0.07f, 0.006f, Side.All);
        On(w, r0 + 0.07f, low, -0.14f, r1 - 0.07f, low + 0.07f, -0.07f, 0.006f, Side.All); On(w, r0 + 0.07f, Head - 0.07f, -0.14f, r1 - 0.07f, Head, -0.07f, 0.006f, Side.All);
        for (int i = 1; i < panes; i++) { float r = r0 + wide * i / panes; On(w, r - 0.025f, low + 0.07f, -0.135f, r + 0.025f, Head - 0.07f, -0.08f, 0.005f, Side.All & ~(Side.Top | Side.Bottom)); }
        foreach (float u in new[] { low + 0.98f, low + 1.86f }) On(w, r0 + 0.07f, u - 0.02f, -0.13f, r1 - 0.07f, u + 0.02f, -0.085f, 0.004f, Side.All & ~(Side.Left | Side.Right));
        // The rod that opens them
        Use(Mat.Paint, Rgb(150, 154, 158, 1.4f));
        float handle = r0 + wide * (1 + seed & 3) / panes + 0.12f;
        m.Rod(w.At(handle, low + 0.98f, -0.03f), w.At(handle, Sill - 1.1f, 0.05f), 0.009f, 5);
        Use(Mat.Glass, new Vector4(0.42f, 0.55f, 0.7f, 1f), null, 0f);
        m.LetsLightBy = true;
        m.Flat(w.At(r0 + 0.05f, low + 0.05f, -0.105f), w.At(r0 + 0.05f, Head - 0.05f, -0.105f), w.At(r1 - 0.05f, Head - 0.05f, -0.105f), w.At(r1 - 0.05f, low + 0.05f, -0.105f), w.N);
        m.LetsLightBy = false;
    }

    /// <summary>The roll-up door of the equipment room.</summary>
    void Shutter(Wall w, float r, float width, float height)
    {
        Use(Mat.Paint, Dark);
        On(w, r - width / 2f - 0.1f, 0f, 0f, r - width / 2f, height, 0.1f, 0.008f); On(w, r + width / 2f, 0f, 0f, r + width / 2f + 0.1f, height, 0.1f, 0.008f);
        On(w, r - width / 2f - 0.14f, height, 0f, r + width / 2f + 0.14f, height + 0.42f, 0.36f, 0.02f);
        Use(Mat.Paint, Rgb(166, 170, 172));
        const float slat = 0.095f;
        for (float u = Under; u < height; u += slat)
        {
            float top = MathF.Min(height, u + slat);
            Vector3 lo0 = w.At(r - width / 2f, u, 0.035f), lo1 = w.At(r + width / 2f, u, 0.035f), mid0 = w.At(r - width / 2f, u + slat * 0.7f, 0.06f), mid1 = w.At(r + width / 2f, u + slat * 0.7f, 0.06f), hi0 = w.At(r - width / 2f, top, 0.035f), hi1 = w.At(r + width / 2f, top, 0.035f);
            m.Flat(lo0, mid0, mid1, lo1, w.N * 0.96f - Vector3.UnitY * 0.3f); m.Flat(mid0, hi0, hi1, mid1, w.N * 0.7f + Vector3.UnitY * 0.7f);
        }
        Use(Mat.Print, Vector4.One); Sign(w, "equipment", r, height + 0.62f, 1.1f);
    }

    // ---- under the roof ----

    void Ceiling()
    {
        Use(Mat.Deck, Rgb(206, 213, 222), m.NewChart("roof", new Vector3(-HX, Roof, -HZ), new Vector3(0f, 0f, 2f * HZ), new Vector3(2f * HX, 0f, 0f), -Vector3.UnitY, 5f));
        m.Flat(new(-HX, Roof, -HZ), new(HX, Roof, -HZ), new(HX, Roof, HZ), new(-HX, Roof, HZ), -Vector3.UnitY);

        const float low = 12.02f, high = 12.86f;
        // Purlins across the trusses: folded channels
        Vector2[] channel = [new(-0.035f, 0f), new(0.035f, 0f), new(0.035f, 0.012f), new(-0.023f, 0.012f), new(-0.023f, 0.26f), new(-0.035f, 0.26f)];
        for (int i = 0; i < 25; i++)
        {
            float x = -HX + 0.05f + i * (2f * HX - 0.1f) / 24f;
            Use(Mat.Paint, Dim(Pale, 0.82f), null, 3.5f);
            m.Extrude(new(x, high + 0.08f, -HZ), new(x, high + 0.08f, HZ), Vector3.UnitX, Vector3.UnitY, channel);
        }
        // A truss over every row of lamps: angles for the chords, bars between
        const int bays = 28;
        Vector2[] chord = [new(-0.075f, 0f), new(0.075f, 0f), new(0.075f, 0.011f), new(0.008f, 0.011f), new(0.008f, 0.08f), new(-0.008f, 0.08f), new(-0.008f, 0.011f), new(-0.075f, 0.011f)];
        for (int row = 0; row < Rows; row++)
        {
            float z = LampZ(row);
            Use(Mat.Paint, Steel, null, 2.5f);
            m.Extrude(new(-HX, low, z), new(HX, low, z), Vector3.UnitZ, Vector3.UnitY, chord);
            m.Extrude(new(-HX, high + 0.08f, z), new(HX, high + 0.08f, z), Vector3.UnitZ, -Vector3.UnitY, chord);
            for (int i = 0; i < bays; i++)
            {
                float x0 = -HX + i * 2f * HX / bays, x1 = -HX + (i + 1) * 2f * HX / bays;
                m.Beam(new(x0, i % 2 == 0 ? low + 0.05f : high + 0.03f, z), new(x1, i % 2 == 0 ? high + 0.03f : low + 0.05f, z), 0.045f, 0.045f, 0f, false);
                if (i % 2 == 1) { m.Beam(new(x0, low + 0.05f, z), new(x0, high + 0.03f, z), 0.03f, 0.03f, 0f, false); m.Oriented(new(x0, high - 0.03f, z), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, new(0.13f, 0.075f, 0.006f), 0f, Side.Back | Side.Front | Side.Bottom); }
                else if (i > 0) m.Oriented(new(x0, low + 0.1f, z), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, new(0.13f, 0.075f, 0.006f), 0f, Side.Back | Side.Front | Side.Top);
            }
            // Down to the arena's lamps
            foreach (int side in new[] { 1, -1 }) foreach (var (x, y) in new[] { (OuterLamp, 9.0f), (InnerLamp, 11.68f) })
            {
                Use(Mat.Paint, Dark);
                m.Rod(new(side * x, y, z), new(side * x, low + 0.02f, z), 0.018f, 6);
                m.Box(new(side * x - 0.09f, low - 0.1f, z - 0.07f), new(side * x + 0.09f, low, z + 0.07f), 0.01f);
                // Its cable, tied to the rod
                if (y < 10f) { var cable = new List<Vector3>(); for (int k = 0; k <= 10; k++) { float t = k / 10f; cable.Add(new(side * x + 0.03f + 0.05f * MathF.Pow(MathF.Sin(t * MathF.PI * 3f), 2f), y + (low - 0.05f - y) * t, z + 0.02f)); } m.Tube(cable, 0.006f, 4); }
            }
        }
        // Rods crossed between the first and the last trusses, against the wind
        Use(Mat.Paint, Steel, null, 3f);
        foreach (int row in new[] { 0, 8 }) for (int i = -3; i < 3; i++)
        {
            float x0 = i * 11.2f, x1 = x0 + 11.2f, z0 = LampZ(row), z1 = LampZ(row + 1);
            m.Rod(new(x0, high, z0), new(x1, high, z1), 0.012f, 4); m.Rod(new(x1, high - 0.03f, z0), new(x0, high - 0.03f, z1), 0.012f, 4);
        }
        // The arena's speakers hang from this
        m.Beam(new(0f, 12.68f, -HZ), new(0f, 12.68f, HZ), 0.14f, 0.18f);

        foreach (int side in new[] { 1, -1 }) AirDuct(side);
        Sprinklers();
        LostBalls();
    }

    /// <summary>A round spiral duct along the hall, with grilles.</summary>
    void AirDuct(int side)
    {
        const float x = 15f, y = 11.35f, radius = 0.42f;
        float from = side > 0 ? -HZ : -44f, to = side > 0 ? 44f : HZ;
        Use(Mat.Paint, Duct with { W = 1.3f }, null, 1.5f);
        const float joint = 2.9f;
        var profile = new List<Vector2>();
        for (float z = from; z < to - 0.01f; z += joint)
        {
            float end = MathF.Min(to, z + joint);
            m.Tube([new(side * x, y, z), new(side * x, y, end)], radius, 18);
            // Where two lengths meet
            m.Lathe(new(side * x, y, z), Vector3.UnitZ, [new(radius, -0.03f), new(radius + 0.018f, -0.028f), new(radius + 0.018f, 0.028f), new(radius, 0.03f)], 18);
        }
        _ = profile;
        float cap = side > 0 ? to : from; int way = side > 0 ? 1 : -1;
        m.Lathe(new(side * x, y, cap), new Vector3(0f, 0f, way), [new(radius, 0f), new(radius * 0.96f, 0.03f), new(0f, 0.045f)], 18);
        // Straps from the trusses
        for (int row = 0; row < Rows; row++)
        {
            float z = LampZ(row);
            if (z < from + 0.5f || z > to - 0.5f) continue;
            Use(Mat.Paint, Steel);
            var strap = new Vector3[21];
            for (int k = 0; k < strap.Length; k++) { float a = MathF.PI * k / 20f; strap[k] = new(side * x + MathF.Cos(a) * (radius + 0.012f), y - MathF.Sin(a) * (radius + 0.012f), z); }
            for (int k = 0; k + 1 < strap.Length; k++) m.Beam(strap[k], strap[k + 1], 0.05f, 0.006f, 0f, false);
            foreach (int hand in new[] { 1, -1 }) m.Rod(new(side * x + hand * (radius + 0.012f), y, z), new(side * x + hand * (radius + 0.012f), 12.02f, z), 0.007f, 4);
        }
        // Outlets on the lower inside
        for (int row = 0; row + 1 < Rows; row++)
        {
            float z = (LampZ(row) + LampZ(row + 1)) / 2f;
            if (z < from + 1f || z > to - 1f) continue;
            var n = Vector3.Normalize(new Vector3(-side * 0.8f, -1f, 0f)); var u = Vector3.Cross(n, Vector3.UnitZ);
            var centre = new Vector3(side * x, y, z) + n * (radius + 0.02f);
            Use(Mat.Paint, Pale); m.Oriented(centre, Vector3.UnitZ, u, n, new(0.46f, 0.17f, 0.05f), 0.008f);
            Use(Mat.Print, Vector4.One, null, 0f);
            m.Picture(centre + n * 0.0515f - Vector3.UnitZ * 0.42f - u * 0.14f, Vector3.UnitZ * 0.84f, u * 0.28f, print["grille"]);
        }
    }

    void Sprinklers()
    {
        foreach (float x in new[] { -3.7f, 11.6f, -26.4f })
        {
            Use(Mat.Paint, Sprinkler, null, 2.6f);
            Pipe(0.03f, new(x, 4f + 0f * x, -HZ + 0.08f), new(x, 12.5f, -HZ + 0.08f), new(x, 12.5f, HZ - 1.4f));
            for (float z = -HZ + 3f; z < HZ - 2f; z += 5.2f)
            {
                m.Rod(new(x, 12.5f, z), new(x, 12.36f, z), 0.012f, 5);
                m.Lathe(new(x, 12.32f, z), Vector3.UnitY, [new(0f, 0f), new(0.035f, 0.002f), new(0.035f, 0.006f), new(0.01f, 0.01f), new(0.012f, 0.045f)], 8);
            }
        }
    }

    /// <summary>There is always one up there.</summary>
    void LostBalls()
    {
        void Ball(Vector3 at, float radius) { Use(Mat.Paint, BallRed, null, 0f); m.Ball(at, radius, 18, 10); }
        Ball(new(-9.55f, 12.32f, LampZ(6) + 0.02f), 0.22f);     // wedged in a truss
        Ball(new(15.2f, 11.35f + 0.42f + 0.21f, LampZ(3) + 3.1f), 0.21f);    // on a duct
        Use(Mat.Paint, White, null, 0f);     // a shuttlecock on a lamp cable's box
        m.Lathe(new(OuterLamp - 0.02f, 12.13f, LampZ(4) + 0.03f), new Vector3(0.2f, 1f, 0.1f), [new(0f, 0f), new(0.013f, 0.004f), new(0.013f, 0.02f), new(0.033f, 0.075f)], 8);
    }

    // ---- what stands around the court. The bleachers take |z| under 32. ----

    void Around()
    {
        foreach (int side in new[] { 1, -1 })
            for (int i = -2; i <= 2; i++) Bench(side * 24.6f + (Random(i + 9, side + 2) - 0.5f) * 0.3f, i * 12.72f + (Random(i + 9, side + 5) - 0.5f) * 1.2f, i * 3 + side);
        Mats(30.4f, 47.2f - 10f, 5, 0); Mats(-30.6f, -36.4f, 7, 1); Mats(-27.4f, 42.6f, 3, 2);
        BallCage(26.1f, 41.2f, 0.12f); BallCage(-26f, -40.4f, -0.2f);
        VaultingBox(31f, -36.4f + 1.9f, 0.05f); VaultingBox(-30.8f, 36.9f + 5f, -0.08f);
        FlipScore(-24.5f, 1.5f); Table(-24.7f, -0.6f);
        Cones(25.4f, -36.6f); Sticks(new Vector3(32.9f, 0f, 34.6f));
        MatCart(28.4f, -42.8f);
        Ropes();
        // Balls that got over the net
        foreach (var (x, z) in new[] { (26.8f, 35.1f), (-25.2f, 37.7f), (24.1f, -40.9f), (-29.3f, -41.8f) }) { Use(Mat.Paint, BallRed, null, 0f); m.Ball(new(x, Under + 0.21f, z), 0.21f, 18, 10); }
    }

    void Bench(float x, float z, int seed)
    {
        const float length = 4.4f;
        foreach (float plank in new[] { -0.115f, 0.115f })
        {
            Use(Mat.Timber, Vary(Maple, seed, (int)(plank * 100f), 0.07f));
            m.Beam(new(x + plank, 0.43f, z - length / 2f), new(x + plank, 0.43f, z + length / 2f), 0.21f, 0.04f, 0.006f);
        }
        Use(Mat.Paint, Steel);
        for (int i = -1; i <= 1; i++)
        {
            float u = z + i * (length / 2f - 0.4f);
            m.Beam(new(x - 0.2f, 0.39f, u), new(x + 0.2f, 0.39f, u), 0.04f, 0.04f);
            foreach (int leg in new[] { 1, -1 }) m.Beam(new(x + leg * 0.15f, 0.37f, u), new(x + leg * 0.21f, Under, u), 0.035f, 0.035f);
        }
        // Someone's things
        float at = z + (Random(seed, 41) - 0.5f) * 3f;
        Use(Mat.Cloth, Vector4.One);
        Use(Mat.Paint, Random(seed, 42) > 0.5f ? Navy : Red, null, 0.3f);
        if (Random(seed, 43) > 0.35f) m.Oriented(new(x, 0.45f + 0.14f, at), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, new(0.14f, 0.14f, 0.3f), 0.07f);
        for (int i = 0; i < 3; i++)
        {
            if (Random(seed + i, 44) < 0.4f) continue;
            Use(Mat.Paint, i == 1 ? Rgb(60, 120, 170, 1.6f) : White, null, 0f);
            m.Lathe(new(x + 0.05f, 0.45f, at + 0.6f + i * 0.17f), Vector3.UnitY, [new(0f, 0f), new(0.034f, 0f), new(0.036f, 0.02f), new(0.036f, 0.17f), new(0.018f, 0.2f), new(0.018f, 0.235f), new(0f, 0.237f)], 10);
        }
    }

    void Mats(float x, float z, int count, int seed)
    {
        for (int i = 0; i < count; i++)
        {
            float dx = (Random(seed * 9 + i, 11) - 0.5f) * 0.2f, dz = (Random(seed * 9 + i, 12) - 0.5f) * 0.28f, turn = (Random(seed * 9 + i, 13) - 0.5f) * 0.05f;
            Use(Mat.Vinyl, Vary((i + seed) % 3 == 2 ? Gold : Navy, seed + i, 14, 0.08f), null, 0.6f);
            m.Oriented(new(x + dx, Under + 0.1f + i * 0.204f, z + dz), new(MathF.Cos(turn), 0f, MathF.Sin(turn)), Vector3.UnitY, new(-MathF.Sin(turn), 0f, MathF.Cos(turn)), new(1f, 0.1f, 1.9f), 0.028f);
        }
    }

    void VaultingBox(float x, float z, float turn)
    {
        Vector3 ax = new(MathF.Cos(turn), 0f, MathF.Sin(turn)), az = new(-ax.Z, 0f, ax.X);
        for (int i = 0; i < 4; i++)
        {
            float half = 0.45f - i * 0.055f, length = 0.85f - i * 0.03f;
            Use(Mat.Timber, Vary(Beech, i, 15, 0.08f));
            m.Oriented(new(x, Under + 0.13f + i * 0.255f, z), ax, Vector3.UnitY, az, new(half, 0.125f, length), 0.01f);
            Use(Mat.Paint, Dark);
            foreach (int end in new[] { 1, -1 }) m.Oriented(new Vector3(x, Under + 0.15f + i * 0.255f, z) + az * end * (length + 0.001f), ax, Vector3.UnitY, az, new(0.09f, 0.022f, 0.002f), 0f, end > 0 ? Side.Front : Side.Back);
        }
        Use(Mat.Vinyl, Rgb(122, 74, 42), null, 0.3f);
        m.Oriented(new(x, Under + 1.02f + 0.075f, z), ax, Vector3.UnitY, az, new(0.29f, 0.075f, 0.77f), 0.05f);
    }

    void BallCage(float x, float z, float turn)
    {
        const float w = 0.55f, l = 1f, bottom = 0.25f, top = 1.12f;
        Vector3 ax = new(MathF.Cos(turn), 0f, MathF.Sin(turn)), az = new(-ax.Z, 0f, ax.X);
        Vector3 P(float a, float y, float b) => new Vector3(x, 0f, z) + ax * a + az * b + new Vector3(0f, y, 0f);
        Use(Mat.Paint, Steel);
        foreach (int a in new[] { 1, -1 }) foreach (int b in new[] { 1, -1 })
        {
            m.Beam(P(a * w, 0.1f, b * l), P(a * w, top, b * l), 0.035f, 0.035f, 0.004f);
            Use(Mat.Paint, Dark); m.Lathe(P(a * w, 0.055f, b * l) - ax * 0.015f, ax, [new(0f, 0f), new(0.05f, 0f), new(0.055f, 0.006f), new(0.055f, 0.024f), new(0.05f, 0.03f), new(0f, 0.03f)], 12);
            Use(Mat.Paint, Steel);
        }
        foreach (float y in new[] { bottom, top }) { foreach (int s in new[] { 1, -1 }) { m.Beam(P(s * w, y, -l), P(s * w, y, l), 0.03f, 0.03f); m.Beam(P(-w, y, s * l), P(w, y, s * l), 0.03f, 0.03f); } }
        Use(Mat.Paint, Rgb(140, 144, 148), null, 0f);
        for (int i = 1; i < 14; i++) { float b = -l + i * 2f * l / 14f; foreach (int s in new[] { 1, -1 }) m.Rod(P(s * w, bottom, b), P(s * w, top, b), 0.0035f, 4); }
        for (int i = 1; i < 8; i++) { float a = -w + i * 2f * w / 8f; foreach (int s in new[] { 1, -1 }) m.Rod(P(a, bottom, s * l), P(a, top, s * l), 0.0035f, 4); }
        for (int i = 1; i < 6; i++) { float y = bottom + i * (top - bottom) / 6f; foreach (int s in new[] { 1, -1 }) { m.Rod(P(s * w, y, -l), P(s * w, y, l), 0.0035f, 4); m.Rod(P(-w, y, s * l), P(w, y, s * l), 0.0035f, 4); } }
        Use(Mat.Paint, Dark); m.Oriented(P(0f, bottom - 0.01f, 0f), ax, Vector3.UnitY, az, new(w, 0.01f, l));
        for (int i = 0; i < 17; i++)
        {
            int layer = i / 8, column = i % 8 % 2, row = i % 8 / 2;
            Use(Mat.Paint, i % 7 == 3 ? Gold : i % 9 == 5 ? Navy : Vary(BallRed, i, 3, 0.08f), null, 0f);
            m.Ball(P(-0.26f + column * 0.52f + (Random(i, 6) - 0.5f) * 0.05f, bottom + 0.21f + layer * 0.36f, -0.72f + row * 0.48f + layer % 2 * 0.2f), 0.21f, 14, 8);
        }
    }

    void FlipScore(float x, float z)
    {
        var w = new Wall(new Vector3(x, 0f, z), new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 0f));
        Use(Mat.Paint, Steel);
        foreach (int s in new[] { 1, -1 }) { m.Beam(w.At(s * 0.4f, 0.05f, 0f), w.At(s * 0.4f, 1.72f, 0f), 0.03f, 0.03f); m.Beam(w.At(s * 0.4f, 0.03f, -0.3f), w.At(s * 0.4f, 0.03f, 0.3f), 0.03f, 0.03f); }
        On(w, -0.5f, 1.2f, -0.015f, 0.5f, 1.76f, 0.02f, 0.005f, Side.All);
        Use(Mat.Print, Vector4.One, null, 0f); Print(w, "flip", 0f, 1.48f, 0.94f, 0.0215f);
    }

    void Table(float x, float z)
    {
        Use(Mat.Timber, Maple); m.Beam(new(x, 0.745f, z - 1f), new(x, 0.745f, z + 1f), 0.76f, 0.03f, 0.006f);
        Use(Mat.Paint, Steel);
        foreach (int a in new[] { 1, -1 }) { m.Beam(new(x - 0.3f, 0.71f, z + a * 0.8f), new(x + 0.3f, 0.71f, z + a * 0.8f), 0.03f, 0.03f); foreach (int b in new[] { 1, -1 }) m.Beam(new(x + b * 0.3f, Under, z + a * 0.8f), new(x + b * 0.3f, 0.7f, z + a * 0.8f), 0.03f, 0.03f); }
        Chair(new(x - 0.75f, Under, z - 0.4f), MathF.PI / 2f + 0.1f); Chair(new(x - 0.8f, Under, z + 0.45f), MathF.PI / 2f - 0.2f);
        Use(Mat.Paint, White, null, 0f); m.Oriented(new(x, 0.765f, z - 0.3f), Vector3.Normalize(new Vector3(1f, 0f, 0.2f)), Vector3.UnitY, Vector3.Normalize(new Vector3(-0.2f, 0f, 1f)), new(0.105f, 0.004f, 0.15f));
        Use(Mat.Paint, Gold, null, 0f); m.Lathe(new(x + 0.1f, 0.76f, z + 0.3f), Vector3.UnitY, [new(0.07f, 0f), new(0.06f, 0.03f), new(0.02f, 0.06f), new(0.012f, 0.09f), new(0f, 0.095f)], 14);
    }

    void Cones(float x, float z)
    {
        for (int i = 0; i < 6; i++)
        {
            Use(Mat.Paint, Vary(Rgb(214, 88, 28), i, 91, 0.1f), null, 0f);
            float y = Under + (i < 4 ? i * 0.045f : 0f), cx = x + (i < 4 ? 0f : (i - 3) * 0.7f), cz = z + (i < 4 ? 0f : (i - 4.5f) * 0.8f);
            m.Box(new(cx - 0.13f, y, cz - 0.13f), new(cx + 0.13f, y + 0.012f, cz + 0.13f)); m.Lathe(new(cx, y + 0.012f, cz), Vector3.UnitY, [new(0.1f, 0f), new(0.025f, 0.33f), new(0.02f, 0.335f), new(0f, 0.336f)], 12);
        }
    }

    /// <summary>Hockey sticks, left over from the last thing played here.</summary>
    void Sticks(Vector3 at)
    {
        for (int i = 0; i < 5; i++)
        {
            float z = at.Z + i * 0.17f; Vector3 foot = new(at.X - 0.42f, Under + 0.04f, z), head = new(at.X + 0.66f, 1.5f, z + (Random(i, 95) - 0.5f) * 0.2f);
            Use(Mat.Paint, i % 2 == 0 ? Dark : Vary(Maple, i, 96, 0.1f), null, 0.7f); m.Beam(foot, head, 0.022f, 0.032f, 0.004f);
            Use(Mat.Paint, i == 3 ? White : Dark, null, 0f); m.Oriented(foot + new Vector3(-0.14f, 0.0f, 0f), Vector3.Normalize(new Vector3(1f, -0.08f, 0f)), Vector3.Normalize(new Vector3(0.08f, 1f, 0f)), Vector3.UnitZ, new(0.15f, 0.036f, 0.005f), 0.002f);
        }
    }

    /// <summary>Thick mats on a trolley, standing up.</summary>
    void MatCart(float x, float z)
    {
        Use(Mat.Paint, Steel); m.Box(new(x - 0.5f, 0.12f, z - 1.3f), new(x + 0.5f, 0.17f, z + 1.3f), 0.006f);
        foreach (int s in new[] { 1, -1 }) { m.Tube([new(x - 0.5f, 0.17f, z + s * 1.28f), new(x - 0.5f, 1.6f, z + s * 1.28f), new(x + 0.5f, 1.6f, z + s * 1.28f), new(x + 0.5f, 0.17f, z + s * 1.28f)], 0.02f, 6); foreach (int t in new[] { 1, -1 }) m.Lathe(new(x + t * 0.4f - 0.02f, 0.06f, z + s * 1.1f), Vector3.UnitX, [new(0f, 0f), new(0.06f, 0f), new(0.06f, 0.04f), new(0f, 0.04f)], 12); }
        for (int i = 0; i < 4; i++) { Use(Mat.Vinyl, i == 2 ? Red : Vary(Navy, i, 97, 0.08f), null, 0.6f); m.Oriented(new(x - 0.36f + i * 0.235f, 0.17f + 0.95f, z + (Random(i, 98) - 0.5f) * 0.1f), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, new(0.105f, 0.95f, 1.2f), 0.03f); }
    }

    /// <summary>Climbing ropes, tied out of the way.</summary>
    void Ropes()
    {
        Use(Mat.Paint, Steel); m.Beam(new(-32.6f, 11.9f, -44.5f), new(-26.5f, 11.9f, -44.5f), 0.08f, 0.1f);
        for (int i = 0; i < 4; i++)
        {
            float x = -31.8f + i * 1.45f; var path = new List<Vector3>();
            for (int k = 0; k <= 24; k++)
            {
                float t = k / 24f, y = 11.85f * (1f - t) + 1.1f * t, pull = MathF.Sin(MathF.Min(1f, t * 1.35f) * MathF.PI / 2f);
                path.Add(new(x + (-32.9f + i * 0.12f - x) * pull * pull * 0.96f, y + (t > 0.75f ? 0f : 0f), -44.5f - 0.35f * pull));
            }
            Use(Mat.Paint, Rgb(178, 150, 108, 0.4f), null, 0f); m.Tube(path, 0.019f, 7);
        }
    }

    // ---- what the arena leaves standing: it isn't shown, but it stops light ----

    void Arena()
    {
        Use(Mat.Proxy, Dim(Vector4.One, 0.06f), null, 0f);
        foreach (int side in new[] { 1, -1 })
        {
            float inner = 28f;
            foreach (var (x, y) in new[] { (28f, 0.74f), (29f, 1.24f), (30f, 1.74f), (31f, 2.24f) }) m.Box(new(side * x, 0.06f, -31.8f), new(side * (x + (x > 30.5f ? 2f : 1f)), y, 31.8f));
            _ = inner;
            m.Box(new(-1.875f, 7.25f, side * 52.5f), new(1.875f, 8.75f, side * 52.36f));
            foreach (float z in new[] { 10.5f, 31.5f }) m.Box(new(-0.9f, 10.4f, side * z - 0.9f), new(0.9f, 12.4f, side * z + 0.9f));
            // The goal: posts, and its frame behind
            float g = side * 40.95f, back = side * 42.7f;
            foreach (int hand in new[] { 1, -1 }) { m.Beam(new(hand * 1.84f, 0f, g), new(hand * 1.84f, 1.75f, g), 0.1f, 0.1f); m.Beam(new(hand * 1.84f, 0.06f, g), new(hand * 1.3f, 0.06f, back), 0.1f, 0.1f); }
            m.Beam(new(-1.84f, 1.75f, g), new(1.84f, 1.75f, g), 0.1f, 0.1f); m.Beam(new(-1.3f, 0.06f, back), new(1.3f, 0.06f, back), 0.1f, 0.1f);
        }
        // The hoods of the lamps
        for (int row = 0; row < Rows; row++) foreach (int side in new[] { 1, -1 }) foreach (var (x, y) in new[] { (OuterLamp, 8.61f), (InnerLamp, 11.28f) })
            m.Lathe(new(side * x, y + 0.02f, LampZ(row)), Vector3.UnitY, [new(1.3f, 0f), new(0.5f, 0.3f), new(0f, 0.32f)], 8);
    }
}
