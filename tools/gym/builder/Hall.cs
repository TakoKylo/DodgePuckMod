using System.Numerics;
using static Model;

/// <summary>The gym, around the parts of the arena that stay: lamps, crowd, scoreboards, speakers and goals.</summary>
sealed partial class Hall : Builder
{
    public Hall(Model model, List<Lamp> lamps, Art art) : base(model, lamps, art, Zone.Hall) { }

    // The playing area. Its walls are where the server's are.
    public const float HW = 22.5f, HL = 45.75f;
    // The hall around it, just inside where the arena's shell was. The scoreboards hang on the end walls.
    public const float HX = 33.7f, HZ = 52.55f, Roof = 13.2f;
    public const float FloorY = 0.03f, WallY = 1.25f, NetY = 3.6f, NetBack = 0.13f, Gallery = 3.7f, PadsY = 2.02f, Sill = 6.2f, Head = 9f, WindowGap = 1.1f;
    public const int Rows = 10;
    public const float OuterLamp = 22.5f, InnerLamp = 7.58f, OuterLampY = 8.6f, InnerLampY = 11.27f, LampRadius = 1.25f;
    public static float LampZ(int row) => -46.91f + row * 10.425f;
    const float Under = 0.012f;     // the floor outside the court
    /// <summary>The windows, from where to where along both long walls: one between every two columns.</summary>
    public static readonly (float from, float to)[] Panes = Enumerable.Range(0, Rows - 1).Select(i => (LampZ(i) + WindowGap, LampZ(i + 1) - WindowGap)).ToArray();

    // Colours as they should look in good light
    static readonly Vector4 WallCream = Rgb(222, 215, 196), Slate = Rgb(108, 124, 142), Blue = Rgb(38, 60, 122), Red = Rgb(150, 36, 38), Gold = Rgb(204, 154, 44);
    static readonly Vector4 Steel = Rgb(96, 102, 110), Pale = Rgb(206, 206, 200), Chalk = Rgb(232, 230, 222), Frame = Rgb(58, 66, 78);
    static readonly Vector4 Maple = Rgb(214, 168, 112), Beech = Rgb(204, 150, 92), Sprinkler = Rgb(158, 34, 30);
    static Vector4 Team(int side) => side > 0 ? Blue : Red;

    /// <summary>A place on a wall: to the right, up and out of it, as seen by who looks at it.</summary>
    readonly record struct Wall(Vector3 O, Vector3 R, Vector3 N)
    {
        public Vector3 At(float r, float u, float n) => O + R * r + new Vector3(0f, u, 0f) + N * n;
    }

    public void Build()
    {
        Steps(("floors", Floors), ("side walls", () => Both(SideWall)), ("end walls", () => Both(EndWall)), ("long walls", () => Both(LongWall)), ("roof", Ceiling), ("around", Around), ("bleachers", Bleachers), ("arena", Arena));
    }

    static void Both(Action<int> build) { build(1); build(-1); }

    // ---- shorthand ----

    void Use(Mat mat, Vector4 tint, Chart chart = null, float split = 1.4f) { On(mat, tint); m.Chart = chart; m.Split = split; m.LetsLightBy = false; }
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
        float height = width / art.PrintAspect(name);
        Vector3 right = w.R * MathF.Cos(turn) + Vector3.UnitY * MathF.Sin(turn), up = Vector3.UnitY * MathF.Cos(turn) - w.R * MathF.Sin(turn);
        m.Picture(w.At(r, u, n) - right * width / 2f - up * height / 2f, right * width, up * height, art.Print(name));
    }

    /// <summary>A flat sign with an edge.</summary>
    void Sign(Wall w, string name, float r, float u, float width, float thick = 0.015f, float turn = 0f, float n = 0f)
    {
        float height = width / art.PrintAspect(name);
        var was = m.Tint;
        m.Mat = Mat.Paint; m.Tint = Dim(Chalk, 0.8f);
        Vector3 right = w.R * MathF.Cos(turn) + Vector3.UnitY * MathF.Sin(turn), up = Vector3.UnitY * MathF.Cos(turn) - w.R * MathF.Sin(turn);
        m.Oriented(w.At(r, u, n + thick / 2f), right, up, w.N, new Vector3(width / 2f, height / 2f, thick / 2f), 0f, Side.All & ~(Side.Back | Side.Front));
        m.Tint = was;
        Print(w, name, r, u, width, n + thick, turn);
    }

    // ---- floors ----

    void Floors()
    {
        Use(Mat.Floor, Vector4.One, m.NewChart("court", new Vector3(-HW, FloorY, -HL), new Vector3(0f, 0f, 2f * HL), new Vector3(2f * HW, 0f, 0f), Vector3.UnitY, 12f));
        m.Flat(new(-HW, FloorY, -HL), new(-HW, FloorY, HL), new(HW, FloorY, HL), new(HW, FloorY, -HL), Vector3.UnitY);
        // Around it vinyl tiles, with a line in the team's colour along the walls. Finely lit: everything that stands there throws a shadow
        foreach (int side in new[] { 1, -1 })
        {
            float x0 = side * (HW + 0.2f), x1 = side * HX;
            Tiled("around " + side, MathF.Min(x0, x1), -HL - 0.2f, MathF.Max(x0, x1), HL + 0.2f, Under, 15f, 1f);
        }
    }

    static readonly Vector4 TileLight = Rgb(190, 186, 174), TileDim = Rgb(178, 173, 161), TileBlue = Rgb(56, 80, 142), TileRed = Rgb(158, 50, 48), TileGold = Rgb(204, 162, 72);

    /// <summary>Vinyl tiles laid one by one, each with its colour, over one piece of the light map.</summary>
    void Tiled(string name, float x0, float z0, float x1, float z1, float y, float density, float bright)
    {
        const float size = 0.375f; float tile = 1f / Model.Tile[Mat.Tiles]; var chart = m.NewChart(name, new(x0, y, z0), X * (x1 - x0), Z * (z1 - z0), Y, density);
        static float[] Lines(float a, float b) { var all = new List<float> { a }; for (int k = (int)MathF.Floor(a / size) + 1; k * size < b - 0.02f; k++) if (k * size > a + 0.02f) all.Add(k * size); all.Add(b); return all.ToArray(); }
        float[] xs = Lines(x0, x1), zs = Lines(z0, z1);
        for (int i = 0; i + 1 < xs.Length; i++) for (int j = 0; j + 1 < zs.Length; j++)
        {
            float x = (xs[i] + xs[i + 1]) / 2f, z = (zs[j] + zs[j + 1]) / 2f; int a = (int)MathF.Floor(x / size), b = (int)MathF.Floor(z / size); var team = z > 0f ? TileBlue : TileRed;
            int edge = (int)(MathF.Min(MathF.Min(x - x0, x1 - x), MathF.Min(z - z0, z1 - z)) / size); static int Of(int v, int n) => (v % n + n) % n;
            var tint = edge == 2 ? team : edge > 2 && Of(a, 6) == 0 && Of(b, 6) == 0 ? team : edge > 2 && Of(a, 6) == 3 && Of(b, 6) == 3 ? TileGold : (a + b & 1) == 0 ? TileLight : TileDim;
            On(Mat.Tiles, Dim(tint, bright * (1f + 0.05f * (Random(a * 31 + 7, b) - 0.5f)))); m.Chart = chart; Corner C(float p, float q) => new(new(p, y, q), Y, new Vector2(p, q) * tile); m.Quad(C(xs[i], zs[j]), C(xs[i + 1], zs[j]), C(xs[i + 1], zs[j + 1]), C(xs[i], zs[j + 1]), Y);
        }
        m.Chart = null;
    }
}
