using System.Numerics;
using static Model;

/// <summary>
/// What is seen through the windows, and by whoever flies out: a winter's evening around the school. On one side (+x) the
/// car park with its buses, the school with the clock on its tower and a lit tree in front, on the other (-x) the pond where
/// everybody plays hockey between four masts, and the woods. Hills all around, the sky, and snow that falls.
/// </summary>
sealed class Outside : Builder
{
    public Outside(Model model, List<Lamp> lamps, Art art) : base(model, lamps, art, Zone.Outside) { }

    /// <summary>How thick the hall's walls are, and where its outer sides stand.</summary>
    public const float Wall = 0.30f; const float WX = Hall.HX + Wall, WZ = Hall.HZ + Wall, Low = -0.16f, Eaves = 13.9f;
    /// <summary>The equipment room sticks out on the side of the car park.</summary>
    const float AX = WX + 4.3f, AZ0 = -43.3f, AZ1 = -34.5f, AY = 3.55f;
    static readonly Vector4 Snowy = Rgb(236, 241, 248), Warm = Rgb(255, 196, 118), Lit = Rgb(255, 208, 138), Bark = Rgb(70, 56, 46, 0.4f), Brick = Rgb(146, 74, 56, 0.5f), Stone = Rgb(206, 200, 186, 0.6f);
    static readonly int[] Two = [-1, 1];

    public void Build()
    {
        Steps(("sky", Dome), ("land", Land), ("hills", Far), ("hall", () => { m.Own = "Shell"; Shell(); m.Own = null; Sills(); }), ("yard", Yard), ("school", School), ("village", Village), ("pond", Pond), ("woods", Woods), ("flakes", Falling)); m.Split = Split;
        // What is stuck in the ground gets the light that is above it
        foreach (var part in m.Parts.Values) if (part.Zone == Zone.Outside && part.Mat is not (Mat.Sky or Mat.Flake or Mat.Halo or Mat.Hill)) for (int i = 0; i < part.Vertices.Count; i++) { var v = part.Vertices[i]; float ground = Height(v.P.X, v.P.Z) + 0.07f; if (v.Probe.Y < ground && Off(v.P.X, v.P.Z, -WX, -WZ, WX, WZ) > -0.01f) { v.Probe.Y = ground; part.Vertices[i] = v; } }
    }

    // ---- the lie of the land ----

    static float Smooth(float a, float b, float v) { float t = Math.Clamp((v - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
    static float Noise(float x, float z, int seed) => Hills.Noise(x, z, seed);
    new static float Rough(float x, float z, int seed) => 0.55f * Noise(x, z, seed) + 0.3f * Noise(x * 2.1f, z * 2.1f, seed + 1) + 0.15f * Noise(x * 4.3f, z * 4.3f, seed + 2);
    /// <summary>How far a place is from a rectangle, below 0 inside.</summary>
    static float Off(float x, float z, float x0, float z0, float x1, float z1) => MathF.Max(MathF.Max(x0 - x, x - x1), MathF.Max(z0 - z, z - z1));

    const float ParkFrom = WX + 5f, ParkTo = WX + 28f, Lane = WX + 16.5f, ParkEnd = 57f, PondX = -WX - 21f, PondZ = 1f, PondRX = 11.5f, PondRZ = 16f;
    /// <summary>The school: where it stands, and the middle of its front, where its door is.</summary>
    const float SX0 = 72f, SX1 = 86f, SZ0 = -9f, SZ1 = 49f, Door = 20f, SchoolHigh = 12.6f;
    /// <summary>How far from the middle the doors at the ends of the hall are.</summary>
    const float DoorAt = 9.4f;
    /// <summary>1 on what has been cleared, 0 off it.</summary>
    static float Cleared(float x, float z)
    {
        float park = Smooth(ParkFrom - 0.5f, ParkFrom + 0.3f, x) * (1f - Smooth(ParkTo - 0.3f, ParkTo + 0.5f, x)) * (1f - Smooth(ParkEnd - 0.4f, ParkEnd + 0.4f, MathF.Abs(z))), road = 1f - Smooth(3.7f, 4.6f, MathF.Abs(x - Lane));
        float path = Smooth(ParkTo - 1f, ParkTo, x) * (1f - Smooth(SX0, SX0 + 1f, x)) * (1f - Smooth(2.2f, 3.0f, MathF.Abs(z - Door))); return MathF.Max(park, MathF.Max(road, path));
    }
    static float OnPond(float x, float z) { float a = (x - PondX) / PondRX, b = (z - PondZ) / PondRZ, wave = 0.05f * MathF.Sin(MathF.Atan2(b, a) * 3f + 1f) + 0.03f * MathF.Sin(MathF.Atan2(b, a) * 7f); return MathF.Sqrt(a * a + b * b) - wave; }

    static float Height(float x, float z)
    {
        float beside = MathF.Max(0f, MathF.Min(MathF.Min(Off(x, z, -WX, -WZ, WX, WZ), Off(x, z, WX, AZ0, AX, AZ1)), Off(x, z, SX0, SZ0, SX1, SZ1))), along = MathF.Abs(x) > WX ? z : x, y = Low;
        // Blown against the walls, and soft waves further off
        float drift = (0.16f + 0.62f * Noise(along * 0.23f, x > 0f ? 1f : 2f, 5)) * MathF.Exp(-beside / 0.95f), open = Smooth(1f, 14f, beside);
        // In front of the doors somebody has shovelled it to the sides
        if (MathF.Abs(x) < WX) { float off = MathF.Abs(MathF.Abs(x) - DoorAt), before = 1f - Smooth(1.9f, 3.1f, beside); drift = drift * (1f - before * (1f - Smooth(1.25f, 1.75f, off))) + 0.42f * MathF.Exp(-MathF.Pow((off - 2.15f) / 0.5f, 2f)) * before; }
        y += drift;
        // Only waves that the net is fine enough for
        float far = Smooth(48f, 92f, beside); y += open * (0.75f * Rough(x / 17f, z / 17f, 9) * (1f - far) + 0.10f * Rough(x / 2.6f, z / 2.6f, 12) * (1f - Smooth(30f, 48f, beside)) - 0.15f + far * (0.30f + 2.4f * (Noise(x / 85f, z / 85f, 14) - 0.4f)));
        float cleared = Cleared(x, z); if (x > 0f)
        {
            // What the plough has pushed to the sides
            float Heap(float at, float wide, float high, int seed) => high * (0.45f + 0.9f * Noise(z * 0.31f, at, seed)) * MathF.Exp(-MathF.Pow((x - at) / wide, 2f)); float inPark = 1f - Smooth(ParkEnd + 1f, ParkEnd + 4f, MathF.Abs(z)), gate = Smooth(2.6f, 4.6f, MathF.Abs(z - Door));
            y += Heap(ParkTo + 1.7f, 1.35f, 1.15f, 21) * inPark * gate + (Heap(Lane - 5.4f, 0.95f, 0.75f, 22) + Heap(Lane + 5.4f, 0.95f, 0.7f, 23)) * (1f - inPark) + Heap(ParkFrom - 1.0f, 0.55f, 0.28f, 24) * inPark;
        }
        else if (x < 0f) { float k = Smooth(1.0f, 1.16f, OnPond(x, z)); y = y * k + (Low - 0.22f) * (1f - k); }
        y = y * (1f - cleared) + (Low - 0.04f + 0.02f * Noise(x * 0.5f, z * 0.2f, 33)) * cleared;
        float r = MathF.Sqrt(x * x + z * z * 0.8f); return y + 30f * MathF.Pow(Smooth(110f, 420f, r), 1.35f) * (0.55f + 0.9f * Noise(x / 120f, z / 120f, 41));
    }
    static Vector3 At(float x, float z, float lift = 0f) => new(x, Height(x, z) + lift, z);
    static Vector3 Up(float x, float z, float e = 0.35f) => Vector3.Normalize(new Vector3(Height(x - e, z) - Height(x + e, z), 2f * e, Height(x, z - e) - Height(x, z + e)));

    /// <summary>Its colour. Where people walk and drive it is grey, and what lies under it comes through.</summary>
    static Vector4 Ground(float x, float z) { float k = Cleared(x, z), worn = 0.6f * Noise(x * 0.33f, z * 0.13f, 51) + 0.4f * Noise(x * 1.1f, z * 0.6f, 52); return new Vector4(Vector3.Lerp(new(Snowy.X, Snowy.Y, Snowy.Z), Vector3.Lerp(new(0.27f, 0.285f, 0.31f), new(0.66f, 0.69f, 0.735f), worn), k), 1f + 0.7f * k); }

    /// <summary>One net over all of it, close-meshed where the lamps shine, with a hole where the hall stands.</summary>
    void Land()
    {
        static float[] Lines(float from, float fine, float step, float to, float grow) { var made = new List<float> { from }; while (made[^1] < to) made.Add(made[^1] + (made[^1] < fine ? step : MathF.Max(step, (made[^1] - made[^2]) * grow))); return made.ToArray(); }
        var right = new List<float> { WX - 0.02f, WX + 0.35f, WX + 0.8f, WX + 1.4f, WX + 2.1f }; right.AddRange(Lines(WX + 2.9f, WX + 44f, 1.05f, 372f, 1.16f)); right.RemoveAll(v => MathF.Abs(v - AX) < 0.4f); right.AddRange([AX - 0.02f, AX + 0.45f]); right.Sort(); var left = new List<float> { WX - 0.02f, WX + 0.35f, WX + 0.8f, WX + 1.4f, WX + 2.1f }; left.AddRange(Lines(WX + 2.9f, WX + 36f, 1.05f, 372f, 1.16f));
        float[] ends = [3f, DoorAt - 3.2f, DoorAt - 2.6f, DoorAt - 2.15f, DoorAt - 1.75f, DoorAt - 1.25f, DoorAt, DoorAt + 1.25f, DoorAt + 1.75f, DoorAt + 2.15f, DoorAt + 2.6f, DoorAt + 3.2f, 16f, 20f, 24f, 28f, 31.5f]; float[] xs = left.Select(v => -v).Reverse().Concat(ends.Reverse().Select(v => -v)).Concat([0f]).Concat(ends).Concat(right).ToArray(); var half = new List<float>(); for (float z = 0.6f; z < WZ - 0.6f; z += 1.2f) if (MathF.Abs(z + AZ0) > 0.6f && MathF.Abs(z + AZ1) > 0.6f) half.Add(z); half.AddRange([-AZ0 - 0.02f, -AZ0 + 0.45f, -AZ1 + 0.02f, -AZ1 - 0.45f]); half.Sort(); half.AddRange([WZ - 0.02f, WZ + 0.35f, WZ + 0.75f, WZ + 1.3f, WZ + 1.9f, WZ + 2.5f]); half.AddRange(Lines(WZ + 3.1f, 62f, 1.6f, 372f, 1.2f)); float[] zs = half.Select(v => -v).Reverse().Concat(half).ToArray();
        m.Split = 0f; int nx = xs.Length, nz = zs.Length; var at = new Vector3[nx, nz]; var up = new Vector3[nx, nz]; Parallel.For(0, nx, i => { for (int j = 0; j < nz; j++) { at[i, j] = At(xs[i], zs[j]); up[i, j] = Up(xs[i], zs[j], xs[i] is > -90f and < 90f ? 0.4f : 6f); } });
        for (int i = 0; i + 1 < nx; i++) for (int j = 0; j + 1 < nz; j++)
        {
            float x = (xs[i] + xs[i + 1]) / 2f, z = (zs[j] + zs[j + 1]) / 2f; if (Off(x, z, -WX, -WZ, WX, WZ) < -0.1f || Off(x, z, WX - 1f, AZ0, AX, AZ1) < -0.05f || x * x + z * z > 385f * 385f) continue;
            Model.Corner C(int a, int b) => new(at[a, b], up[a, b], new Vector2(at[a, b].X, at[a, b].Z) / Model.Tile[Mat.Snow]); On(Mat.Snow); Shaded(C(i, j), C(i + 1, j), C(i + 1, j + 1), C(i, j + 1), Y, c => Ground(c.P.X, c.P.Z));
        }
        m.Split = Split;
    }

    void Tinted(Vector3 @out, params (Model.Corner at, Vector4 tint)[] four)
    {
        m.Quad(four[0].at, four[1].at, four[2].at, four[3].at, @out); var made = m.Parts[(m.Zone, m.Mat, m.Own)].Vertices; for (int i = made.Count - 4; i < made.Count; i++) { var v = made[i]; foreach (var (at, tint) in four) if (at.P == v.P) { v.Tint = tint; break; } made[i] = v; }
    }

    /// <summary>A piece with a tint of its own at each corner.</summary>
    void Shaded(Model.Corner a, Model.Corner b, Model.Corner c, Model.Corner d, Vector3 @out, Func<Model.Corner, Vector4> tint)
    {
        var part = m.Parts.GetValueOrDefault((m.Zone, m.Mat, m.Own)); int from = part?.Vertices.Count ?? 0; float split = m.Split; m.Split = 0f; m.Quad(a, b, c, d, @out); m.Split = split; part = m.Parts[(m.Zone, m.Mat, m.Own)];
        for (int i = from; i < part.Vertices.Count; i++) { var v = part.Vertices[i]; v.Tint = tint(new(v.P, v.N, v.Uv)); part.Vertices[i] = v; }
    }

    /// <summary>
    /// What closes the view: wooded hills, and mountains whose tops still have the last sun on them. Pushed together, and smaller
    /// for that: from here it looks the same, but whatever is beyond 800 m the game paints its own sky over.
    /// </summary>
    new void Far()
    {
        const int around = 620, rows = 27; On(Mat.Hill); m.Split = 0f; var p = new Vector3[around + 1, rows + 1]; var n = new Vector3[around + 1, rows + 1]; float R1(int j) => Hills.From + (Hills.To - Hills.From) * MathF.Pow(j / (float)rows, 0.94f);
        float High(float x, float z) { float r = MathF.Sqrt(x * x + z * z), k = Smooth(Hills.From, Hills.From + 60f, r); return k >= 1f ? Hills.Height(x, z) : Hills.Height(x, z) * k + (Height(x, z) - 6f) * (1f - k); }
        Parallel.For(0, around + 1, i => { float a = MathF.Tau * (i % around) / around, c = MathF.Cos(a), d = MathF.Sin(a); for (int j = 0; j <= rows; j++) { float r = R1(j), x = c * r, z = d * r; float near = Hills.From + (r - Hills.From) * 0.42f, k = near / r; p[i, j] = new(x * k, 2f + (High(x, z) - 2f) * k, z * k); n[i, j] = Vector3.Normalize(new(High(x - 3f, z) - High(x + 3f, z), 6f, High(x, z - 3f) - High(x, z + 3f))); } });
        for (int i = 0; i < around; i++) for (int j = 0; j < rows; j++) { Model.Corner C(int a, int b) => new(p[a, b], n[a, b], new(a / (float)around, (R1(b) - Hills.From) / (Hills.To - Hills.From))); m.Quad(C(i, j), C(i + 1, j), C(i + 1, j + 1), C(i, j + 1), Y); }
        m.Split = Split;
    }

    /// <summary>The shader moves it along with whoever looks.</summary>
    void Dome()
    {
        On(Mat.Sky); m.Split = 0f; const int around = 32, rows = 10; Vector3 P(int i, int j) { float a = MathF.Tau * i / around, b = -0.12f + (MathF.PI / 2f + 0.12f) * j / rows; return new(MathF.Cos(a) * MathF.Cos(b), MathF.Sin(b), MathF.Sin(a) * MathF.Cos(b)); }
        for (int i = 0; i < around; i++) for (int j = 0; j < rows; j++) { Model.Corner C(int a, int b) => new(P(a, b), -P(a, b), default); m.Quad(C(i, j), C(i + 1, j), C(i + 1, j + 1), C(i, j + 1), -P(i, j)); }
        m.Split = Split;
    }

    // ---- the hall from outside ----

    /// <summary>Its walls and its roof. Nobody inside sees any of this: the mod leaves it out for them.</summary>
    void Shell()
    {
        const float foot = Low - 0.4f; void Box(Vector3 a, Vector3 b, float bevel = 0f) => m.Box(a, b, bevel); var dark = Dim(Brick, 0.88f);
        // A course of stone from pilaster to pilaster. Behind one it would be black, and that would show beside it
        void Course(float from, float to, IEnumerable<float> pilasters, Action<float, float> lay) { foreach (float at in pilasters.Order().Append(to + 0.44f)) { float end = MathF.Min(to, at - 0.44f); if (end > from + 0.05f) lay(from, end); from = MathF.Max(from, at + 0.44f); } }
        foreach (int s in Two)
        {
            // The long sides: brick between pilasters, stone under and over the windows. The equipment room opens into the hall
            var n = X * s; var right = Right(n); On(Mat.Block, Brick); float Along(float a, float b) => right.Z > 0f ? WZ + a : WZ - b; var holes = Hall.Panes.Select(p => new Vector4(Along(p.from, p.to), Hall.Sill - foot, Along(p.from, p.to) + p.to - p.from, Hall.Head - foot)).ToList(); if (s > 0) holes.Add(new(Along(AZ0, AZ1), 0f, Along(AZ0, AZ1) + AZ1 - AZ0, AY - foot));
            // Nothing where something stands on it: a corner behind that would be black, and with it the brick as far as the next
            holes.Add(new(0f, 0f, 2f * WZ, 0.55f - foot)); holes.Add(new(0f, Hall.Sill - 0.34f - foot, 2f * WZ, Hall.Sill - 0.07f - foot)); holes.Add(new(0f, Eaves - 0.36f - foot, 2f * WZ, Eaves - foot)); foreach (var (from, to) in Hall.Panes) holes.Add(new(Along(from - 0.28f, to + 0.28f), Hall.Head - foot, Along(from - 0.28f, to + 0.28f) + to - from + 0.56f, Hall.Head + 0.34f - foot)); for (int k = 0; k < Hall.Rows; k++) { float z = Hall.LampZ(k); holes.Add(new(Along(z - 0.44f, z + 0.44f), 0f, Along(z - 0.44f, z + 0.44f) + 0.88f, Eaves - foot)); }
            m.Split = 0.95f; Sheeting(new(s * WX, foot, right.Z > 0f ? -WZ : WZ), right * (2f * WZ), Y * (Eaves - foot), holes.ToArray()); m.Split = 2.6f;
            var along = Enumerable.Range(0, Hall.Rows).Select(Hall.LampZ).ToArray(); On(Mat.Concrete, Stone); foreach (var (z0, z1) in s < 0 ? new[] { (-WZ, WZ) } : new[] { (-WZ, AZ0), (AZ1, WZ) }) Course(z0, z1, along, (a, b) => Box(new(s * WX, foot, a), new(s * (WX + 0.08f), 0.55f, b), 0.01f)); Course(-WZ, WZ, along, (a, b) => Box(new(s * WX, Hall.Sill - 0.34f, a), new(s * (WX + 0.06f), Hall.Sill - 0.07f, b), 0.01f)); foreach (var (from, to) in Hall.Panes) Box(new(s * WX, Hall.Head, from - 0.28f), new(s * (WX + 0.06f), Hall.Head + 0.34f, to + 0.28f), 0.01f);
            On(Mat.Block, dark); for (int k = 0; k < Hall.Rows; k++) { float z = Hall.LampZ(k); bool over = s > 0 && z > AZ0 - 0.5f && z < AZ1 + 0.5f; Box(new(s * WX, over ? AY : foot, z - 0.44f), new(s * (WX + 0.22f), Eaves - 0.36f, z + 0.44f)); }
            On(Mat.Concrete, Stone); Box(new(s * (WX - 0.02f), Eaves - 0.36f, -WZ - 0.24f), new(s * (WX + 0.28f), Eaves - 0.04f, WZ + 0.24f), 0.02f);
            On(Mat.Paint, Rgb(70, 74, 80, 0.8f)); foreach (int k in new[] { 1, 4, 8 }) { float z = Hall.LampZ(k) + 0.72f; m.Tube([new(s * (WX + 0.12f), Eaves - 0.36f, z), new(s * (WX + 0.12f), Low + 0.35f, z), new(s * (WX + 0.3f), Low + 0.1f, z)], 0.055f, 9); foreach (float y in new[] { 2.4f, 5.2f, 8f, 11f }) Box(new(s * WX, y - 0.03f, z - 0.075f), new(s * (WX + 0.18f), y + 0.03f, z + 0.075f)); }

            // Its ends: a name in lights, the ways out of the corridors, and stairs down from the gallery
            float[] across = [-WX + 0.44f, -17.2f, 17.2f, WX - 0.44f]; n = Z * s; right = Right(n); On(Mat.Block, Brick); m.Split = 0.55f; Vector4 Between(float x0, float x1, float y0, float y1) => new(WX + (right.X > 0f ? x0 : -x1), y0 - foot, WX + (right.X > 0f ? x1 : -x0), y1 - foot);
            Sheeting(new(right.X > 0f ? -WX : WX, foot, s * WZ), right * (2f * WX), Y * (Eaves - foot), new[] { Between(-WX, WX, foot, 0.55f), Between(-WX, WX, 5.86f, 6.13f), Between(-WX, WX, Eaves - 0.36f, Eaves), Between(-DoorAt - 0.62f, -DoorAt + 0.62f, foot, Low + 2.21f), Between(DoorAt - 0.62f, DoorAt + 0.62f, foot, Low + 2.21f), Between(24.5f - 0.62f, 24.5f + 0.62f, 3.9f, 6.11f) }.Concat(across.Select(x => Between(x - 0.44f, x + 0.44f, foot, Eaves))).ToArray()); m.Split = 1.4f; On(Mat.Concrete, Stone); Course(-WX, WX, across, (a, b) => Box(new(a, foot, s * WZ), new(b, 0.55f, s * (WZ + 0.08f)), 0.01f)); Course(-WX, WX, across, (a, b) => Box(new(a, 5.86f, s * WZ), new(b, 6.13f, s * (WZ + 0.06f)), 0.01f)); Box(new(-WX - 0.24f, Eaves - 0.36f, s * (WZ - 0.02f)), new(WX + 0.24f, Eaves - 0.04f, s * (WZ + 0.28f)), 0.02f);
            On(Mat.Block, dark); foreach (float x in across) Box(new(x - 0.44f, foot, s * WZ), new(x + 0.44f, Eaves - 0.36f, s * (WZ + 0.22f)));
            m.Split = 0f; var name = Outline.Text(s > 0 ? "PUCK CITY SCHOOL" : "HOME OF THE DUCKS", "Graduate", 0.05f); const float size = 1.9f; var start = new Vector3(0f, 8.7f, s * (WZ + 0.05f)) - right * (name.Size.X * size / 2f); m.Raise(name, start, right, Y, size, 0.1f, () => m.Shining(Rgb(255, 244, 222), 1.15f), () => On(Mat.Paint, Dark)); lamps.Add(Lamp.Panel(zone, new(0f, 9.5f, s * (WZ + 0.3f)), right * (name.Size.X * size / 2f), Vector3.Cross(n, right) * 0.6f, L(Rgb(255, 236, 206), 3.4f)));
            foreach (int e in Two)
            {
                float x = e * DoorAt; In(Stand(new(x, Low, s * WZ), Z * -s), () => SideDoor(e * s)); m.Split = 0f; On(Mat.Paint, Rgb(208, 212, 218)); Box(new(x - 0.9f, 2.45f, s * WZ), new(x + 0.9f, 2.55f, s * (WZ + 1.1f)), 0.02f); Lump(new(x, 2.55f, s * (WZ + 0.55f)), 0.92f, 0.5f, 0.2f);
                m.Shining(Lit, 1.5f); Box(new(x - 0.18f, 2.34f, s * (WZ + 0.1f)), new(x + 0.18f, 2.42f, s * (WZ + 0.22f)), 0.02f); m.Halo(new(x, 2.36f, s * (WZ + 0.2f)), 1.1f, Lit, 0.4f, Shine.Steady, 0f, Z * s); lamps.Add(Lamp.Bulb(zone, new(x, 2.2f, s * (WZ + 0.8f)), 0.12f, L(Warm, 110f)));
            }
            In(Stand(new(24.5f, 3.9f, s * WZ), Z * -s), FireStairs); lamps.Add(Lamp.Bulb(zone, new(24.5f, 6.3f, s * (WZ + 0.85f)), 0.12f, L(Warm, 90f)));

            for (int k = 0; k < 150; k++) { float z = (R(k, 90) * 2f - 1f) * WZ; Icicle(new(s * (WX + 0.24f), Eaves - 0.36f, z), 0.08f + 0.5f * MathF.Pow(R(k + 400, 91), 2.4f)); }
        }

        // A flat roof under snow: a rim of brick with a stone cap, chimneys for the air, and every ball that was ever thrown too high
        const float deck = 13.35f, inx = WX - 0.36f, inz = WZ - 0.36f; m.Split = 3f; foreach (int s in Two) { On(Mat.Block, dark); m.Flat(new(s * inx, deck, -inz), new(s * inx, deck, inz), new(s * inx, Eaves, inz), new(s * inx, Eaves, -inz), X * -s); m.Flat(new(-inx, deck, s * inz), new(inx, deck, s * inz), new(inx, Eaves, s * inz), new(-inx, Eaves, s * inz), Z * -s); On(Mat.Concrete, Stone); Box(new(s * (inx - 0.06f), Eaves - 0.04f, -WZ - 0.1f), new(s * (WX + 0.1f), Eaves + 0.06f, WZ + 0.1f), 0.015f); Box(new(-inx, Eaves - 0.04f, s * (inz - 0.06f)), new(inx, Eaves + 0.06f, s * (WZ + 0.1f)), 0.015f); }
        float Deep(float x, float z) => deck + 0.20f + 0.16f * Rough(x / 6f, z / 6f, 61) + 0.34f * MathF.Exp(-MathF.Min(inx - MathF.Abs(x), inz - MathF.Abs(z)) / 0.7f) * (0.5f + Noise(x * 0.2f, z * 0.2f, 62)); On(Mat.Snow, Snowy); m.Split = 0f; m.Sheet(48, 72, (u, v) => { float x = inx * (2f * u - 1f), z = inz * (2f * v - 1f); return new(x, Deep(x, z), z); }, new(2f * inx / 2.6f, 2f * inz / 2.6f), Y);
        foreach (int s in Two) { Heaped(new(s * (WX - 0.16f), Eaves + 0.05f, -WZ), new(s * (WX - 0.16f), Eaves + 0.05f, WZ), 0.44f, 0.17f, 70 + s); Heaped(new(-WX, Eaves + 0.05f, s * (WZ - 0.16f)), new(WX, Eaves + 0.05f, s * (WZ - 0.16f)), 0.44f, 0.17f, 75 + s); }
        foreach (var (x, z) in new[] { (-15f, -31f), (15f, -20f), (-15f, 12f), (15f, 30f), (4f, 2f) }) { On(Mat.Steel, Rgb(150, 155, 162, 0.7f)); m.Lathe(new(x, deck, z), Y, [new(0.42f, 0f), new(0.42f, 0.95f), new(0.62f, 1.0f), new(0.66f, 1.12f), new(0.5f, 1.3f), new(0f, 1.38f)], 18); Lump(new(x, deck + 1.26f, z), 0.52f, 0.52f, 0.24f); }
        foreach (var (x, z) in new[] { (-6f, -12f), (7f, 16f) }) { On(Mat.Paint, Rgb(186, 190, 192)); Box(new(x - 1.5f, deck, z - 0.95f), new(x + 1.5f, deck + 1.45f, z + 0.95f), 0.03f); On(Mat.Paint, Dark); foreach (int f in Two) for (int g = 0; g < 9; g++) m.Oriented(new(x + f * 0.72f, deck + 0.35f + g * 0.11f, z - 0.955f), X, Y, Z, new(0.6f, 0.035f, 0.008f)); Lump(new(x, deck + 1.44f, z), 1.5f, 0.95f, 0.36f); }
        foreach (var (x, z, c) in new[] { (-21f, 7f, 0), (-20.2f, 7.9f, 0), (11f, -33f, 1), (24f, 2f, 0), (-4f, 27f, 0), (18f, 41f, 2), (-27f, -22f, 0) }) { On(Mat.Paint, c == 0 ? Rgb(196, 46, 34) : c == 1 ? Rgb(40, 80, 190) : Yellow); var at = new Vector3(x, Deep(x, z) + 0.12f, z); m.Ball(at, 0.25f, 18, 12); Lump(at + Y * 0.17f, 0.14f, 0.14f, 0.1f); }

        // The equipment room: a low box against the side, a lamp and two bins beside it
        m.Split = 2.6f; On(Mat.Block, Dim(Brick, 1.05f)); m.Flat(new(AX, foot, AZ0), new(AX, foot, AZ1), new(AX, AY, AZ1), new(AX, AY, AZ0), X); foreach (var (z, f) in new[] { (AZ0, -1f), (AZ1, 1f) }) m.Flat(new(WX, foot, z), new(AX, foot, z), new(AX, AY, z), new(WX, AY, z), Z * f); On(Mat.Concrete, Stone); Box(new(WX, AY, AZ0 - 0.08f), new(AX + 0.08f, AY + 0.1f, AZ1 + 0.08f), 0.015f); Box(new(AX, foot, AZ0), new(AX + 0.06f, 0.4f, AZ1), 0.01f);
        On(Mat.Snow, Snowy); m.Split = 0f; m.Sheet(12, 24, (u, v) => { float a = 2f * v - 1f, edge = MathF.Pow(MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(a), 9f)) * MathF.Max(0f, 1f - MathF.Pow(u, 9f)), 0.45f), x = WX + (AX - WX + 0.1f) * u, z = (AZ0 + AZ1) / 2f + (AZ1 - AZ0 + 0.2f) / 2f * a; return new(x, AY + 0.09f + edge * (0.30f + 0.16f * Rough(x / 2f, z / 2f, 63) + 0.2f * MathF.Exp(-(x - WX) / 0.8f)), z); }, new(1.7f, 3.4f), Y);
        In(Stand(new(AX, 0f, (AZ0 + AZ1) / 2f), -X), () => { On(Mat.Paint, Dark); Panel(0f, 2.75f, 0.24f, 0.16f, 0.02f, -0.09f, 0f, 0.01f); m.Shining(Lit, 1.6f); Panel(0f, 2.72f, 0.2f, 0.09f, 0.02f, -0.12f, -0.09f, 0.01f); m.Halo(P(0f, 2.7f, -0.2f), 1.2f, Lit, 0.4f, Shine.Steady, 0f, D(-Z)); }); lamps.Add(Lamp.Bulb(zone, new(AX + 0.8f, 2.6f, (AZ0 + AZ1) / 2f), 0.12f, L(Warm, 130f)));
        foreach (var (z, c) in new[] { (AZ1 + 1.2f, Rgb(40, 92, 60)), (AZ1 + 2.75f, Rgb(52, 74, 120)) }) In(Stand(At(WX + 0.95f, z, -0.05f), -X), () => Skip(c)); m.Split = Split;
    }

    /// <summary>What lies on the windows and hangs over them.</summary>
    void Sills()
    {
        foreach (int s in Two)
            // Snow blown against the panes, and icicles above them
            foreach (var (from, to) in Hall.Panes)
            {
                m.Split = 0f; On(Mat.Snow, Dim(Snowy, 1.5f)); float High(float z) => 0.085f + 0.12f * MathF.Pow(Noise(z * 1.1f, s * 3f, 91), 1.3f) + 0.045f * Noise(z * 4.7f, s, 92); float inner = Hall.HX + 0.143f, outer = WX + 0.075f;
                m.Sheet(150, 5, (u, v) => { float z = from + 0.01f + (to - from - 0.02f) * u, h = High(z), t = v * 5f, x = t < 4f ? inner + (outer - inner) * MathF.Pow(t / 4f, 0.8f) : outer, y = Hall.Sill + 0.03f - 0.05f * (x - inner) / (outer - inner) + (t < 4f ? h * MathF.Sqrt(MathF.Max(0f, 1f - MathF.Pow(t / 4.25f, 3f))) * (1f + 0.25f * (1f - t / 4f)) : -0.012f); return new(s * x, y, z); }, new((to - from) / 1.3f, 0.2f), Y);
                // Its flat side, against the panes
                m.Sheet(150, 1, (u, v) => { float z = from + 0.01f + (to - from - 0.02f) * u; return new(s * inner, Hall.Sill + 0.02f + v * (0.01f + 1.25f * High(z)), z); }, new((to - from) / 1.3f, 0.15f), X * -s);
                for (int k = 0; k < 19; k++) { int seed = (int)(from * 7f) + k * 13 + s * 5; float z = from + (to - from) * (k + R(seed, 93)) / 19f; Icicle(new(s * (WX - 0.03f - 0.05f * R(seed, 94)), Hall.Head + 0.004f, z), 0.05f + 0.26f * MathF.Pow(R(seed, 95), 2.4f)); }
            }
        m.Split = Split;
    }

    /// <summary>Snow along a ledge.</summary>
    void Heaped(Vector3 from, Vector3 to, float wide, float high, int seed)
    {
        float length = (to - from).Length(); var side = Vector3.Normalize(Vector3.Cross(Y, to - from)); On(Mat.Snow, Snowy); m.Split = 0f; m.Sheet(Math.Max(4, (int)(length / 0.8f)), 6, (u, v) => { float a = 2f * v - 1f, k = 0.55f + 0.9f * Noise(u * length * 0.55f, seed, 64), end = MathF.Sqrt(MathF.Min(1f, MathF.Min(u, 1f - u) * length / 0.15f)); return Vector3.Lerp(from, to, u) + side * (a * wide / 2f * (0.94f + 0.12f * Noise(u * length * 0.8f, seed + 9f, 65))) + Y * (high * k * end * MathF.Pow(MathF.Max(0f, 1f - a * a * a * a), 0.6f)); }, new(length / 2.6f, wide / 2.6f), Y);
    }

    /// <summary>A bin on wheels, big enough for a school's paper, its lid under snow.</summary>
    void Skip(Vector4 color)
    {
        m.Split = 0f; On(Mat.Paint, color); Cut([V(-0.62f, 0.2f), V(0.62f, 0.2f), V(0.68f, 1.12f), V(-0.68f, 1.12f)], P(0f, 0f, 0f), D(X), D(Y), -D(Z), -0.46f, 0.46f, 0.03f, true, true); Block(-0.72f, 1.1f, -0.53f, 0.72f, 1.17f, 0.52f, 0.02f); foreach (int s in Two) { Block(s * 0.68f - 0.03f, 0.95f, -0.12f, s * 0.68f + 0.1f * s + 0.03f, 1.0f, 0.12f, 0.01f); On(Mat.Rubber, Black); foreach (float z in new[] { -0.36f, 0.36f }) Bar(V(s * 0.5f - 0.03f, 0.1f, z), V(s * 0.5f + 0.03f, 0.1f, z), 0.1f, 12); On(Mat.Paint, color); } for (int k = -2; k <= 2; k++) Block(k * 0.22f - 0.02f, 0.3f, -0.478f, k * 0.22f + 0.02f, 1.02f, -0.45f, 0.004f); Lump(P(0f, 1.16f, 0f), 0.52f, 0.7f, 0.26f);
    }

    /// <summary>From the door of the gallery down to the yard: gratings between two beams, rails, snow on every step. The landing's top is at 0.</summary>
    void FireStairs()
    {
        SideDoor(1, false); const int steps = 20; const float rise = 0.2f, going = 0.27f, x0 = 1.05f; var steel = Rgb(92, 97, 104, 0.8f); float Y1(float x) => x <= x0 ? 0f : -(x - x0) / going * rise; m.Split = 0f;
        On(Mat.Paint, steel); foreach (float z in new[] { -1.4f, -0.04f }) { Block(-1.05f, -0.16f, z - 0.03f, x0, -0.02f, z + 0.03f, 0.004f); Strip(V(x0, -0.09f, z), V(x0 + steps * going, -steps * rise - 0.09f, z), 0.05f, 0.2f); } foreach (float x in new[] { -1.02f, 1.0f }) { Block(x - 0.03f, -0.16f, -1.4f, x + 0.03f, -0.02f, -0.04f, 0.004f); Bar(V(x, -4.4f, -1.36f), V(x, -0.1f, -1.36f), 0.05f, 8); Bar(V(x, -1.4f, 0f), V(x, -0.12f, -1.3f), 0.03f, 6); }
        On(Mat.Steel, Plated); for (int k = 0; k < 24; k++) Block(-1.02f + 0.086f * k, -0.03f, -1.38f, -1.012f + 0.086f * k, 0f, -0.06f); for (int k = 0; k < 4; k++) Block(-1.02f, -0.012f, -1.2f + 0.3f * k, 1.02f, -0.004f, -1.19f + 0.3f * k); for (int k = 0; k < steps; k++) { float x = x0 + k * going, y = -(k + 1) * rise; Block(x, y - 0.03f, -1.37f, x + going + 0.02f, y, -0.07f, 0.003f); }
        On(Mat.Paint, steel); void Rail(float z, float from) { foreach (float h in new[] { 0.55f, 1.05f }) { Bar(V(from, h, z), V(x0, h, z), 0.021f, 8); Bar(V(x0, h, z), V(x0 + steps * going, h - steps * rise, z), 0.021f, 8); } for (int k = 0; k <= 6; k++) { float x = x0 + k * steps * going / 6f; Bar(V(x, Y1(x) - 0.06f, z), V(x, Y1(x) + 1.05f, z), 0.021f, 8); } } Rail(-1.4f, -1.02f); foreach (float x in new[] { -1.02f, 0f }) Bar(V(x, -0.06f, -1.4f), V(x, 1.05f, -1.4f), 0.021f, 8); foreach (float h in new[] { 0.55f, 1.05f }) Bar(V(-1.02f, h, -1.4f), V(-1.02f, h, -0.04f), 0.021f, 8);
        for (int k = 0; k < steps; k++) { float x = x0 + k * going, y = -(k + 1) * rise; Lump(P(x + going / 2f, y - 0.004f, -0.72f), MathF.Abs(D(X).X) > 0.5f ? going / 2f : 0.6f, 0.6f, 0.05f + 0.05f * R(k, 66)); } Lump(P(0f, -0.004f, -0.95f), 0.95f, 0.42f, 0.09f); m.Shining(Lit, 1.5f); Block(-0.18f, 2.42f, -0.2f, 0.18f, 2.5f, -0.08f, 0.02f); m.Halo(P(0f, 2.42f, -0.2f), 1.0f, Lit, 0.4f, Shine.Steady, 0f, D(-Z));
    }

    /// <summary>A flat wall with holes (metres along right and up), without a light map.</summary>
    void Sheeting(Vector3 lowerLeft, Vector3 right, Vector3 up, params Vector4[] holes)
    {
        var n = Vector3.Normalize(Vector3.Cross(up, right)); float w = right.Length(), h = up.Length(), tile = 1f / Model.Tile[m.Mat]; Vector3 r = right / w, u = up / h; float[] Cuts(float to, Func<Vector4, float> a, Func<Vector4, float> b) => holes.SelectMany(o => new[] { a(o), b(o) }).Append(0f).Append(to).Select(v => Math.Clamp(v, 0f, to)).Distinct().OrderBy(v => v).ToArray();
        float[] xs = Cuts(w, o => o.X, o => o.Z), ys = Cuts(h, o => o.Y, o => o.W); Model.Corner C(float a, float b) => new(lowerLeft + r * a + u * b, n, new Vector2(a, b) * tile);
        for (int i = 0; i + 1 < xs.Length; i++) for (int j = 0; j + 1 < ys.Length; j++) { float x = (xs[i] + xs[i + 1]) / 2f, y = (ys[j] + ys[j + 1]) / 2f; if (!holes.Any(o => x > o.X && x < o.Z && y > o.Y && y < o.W)) m.Quad(C(xs[i], ys[j]), C(xs[i + 1], ys[j]), C(xs[i + 1], ys[j + 1]), C(xs[i], ys[j + 1]), n); }
    }

    /// <summary>A door for the staff as it looks from outside: steel, a window with light behind it, a grid to knock the snow off, a shovel beside it.</summary>
    void SideDoor(int hung, bool ground = true)
    {
        var steel = Rgb(74, 79, 87, 0.9f); On(Mat.Paint, Rgb(46, 49, 55, 0.9f)); foreach (int s in new[] { -1, 1 }) Block(s * 0.565f - 0.055f, 0f, -0.1f, s * 0.565f + 0.055f, 2.2f, 0f, 0.008f); Block(-0.62f, 2.1f, -0.1f, 0.62f, 2.21f, 0f, 0.008f);
        Vector4 pane = new(-0.13f, 1.35f, 0.13f, 1.82f); On(Mat.Paint, steel); Board(-0.51f, 0.02f, 0.51f, 2.1f, -0.06f, pane); Hollow(pane.X, pane.Y, pane.Z, pane.W, -0.06f, -0.02f, false); m.Shining(Lit, 0.62f); Block(pane.X, pane.Y, -0.021f, pane.Z, pane.W, -0.02f, 0f, Model.Side.Back);
        On(Mat.Rubber, Rgb(20, 21, 24)); foreach (var (a, b) in new[] { (V(pane.X, pane.Y, -0.064f), V(pane.Z, pane.Y, -0.064f)), (V(pane.X, pane.W, -0.064f), V(pane.Z, pane.W, -0.064f)), (V(pane.X, pane.Y, -0.064f), V(pane.X, pane.W, -0.064f)), (V(pane.Z, pane.Y, -0.064f), V(pane.Z, pane.W, -0.064f)) }) Strip(a, b, 0.018f, 0.012f, 0.003f); On(Mat.Steel, Dark); for (int k = 1; k < 4; k++) Bar(V(pane.X, pane.Y + 0.118f * k, -0.03f), V(pane.Z, pane.Y + 0.118f * k, -0.03f), 0.0035f, 5); for (int k = 1; k < 3; k++) Bar(V(pane.X + 0.087f * k, pane.Y, -0.031f), V(pane.X + 0.087f * k, pane.W, -0.031f), 0.0035f, 5);
        On(Mat.Steel, Alu); Block(-0.47f, 0.06f, -0.0625f, 0.47f, 0.32f, -0.06f, 0.0008f); foreach (int a in new[] { -1, 1 }) foreach (float y in new[] { 0.085f, 0.295f }) for (int k = 0; k < 2; k++) Screw(a * (0.45f - 0.3f * k), y, -0.0625f, -Z, 0.006f);
        float grip = hung * 0.41f; Panel(grip, 1.03f, 0.075f, 0.32f, 0.008f, -0.064f, -0.06f, 0.001f, false); On(Mat.Steel, Plated); Pipe(0.0115f, 10, false, V(grip, 0.93f, -0.063f), V(grip, 0.93f, -0.1f), V(grip, 0.945f, -0.118f), V(grip, 1.115f, -0.118f), V(grip, 1.13f, -0.1f), V(grip, 1.13f, -0.063f)); Turned(V(grip, 0.895f, -0.064f), -Z, 14, V(0.0135f, 0f), V(0.0125f, 0.006f), V(0f, 0.007f)); foreach (float y in new[] { 0.3f, 1.05f, 1.8f }) { Bar(V(-hung * 0.512f, y - 0.055f, -0.066f), V(-hung * 0.512f, y + 0.055f, -0.066f), 0.012f, 10); Block(-hung * 0.512f - 0.035f, y - 0.05f, -0.0635f, -hung * 0.512f + 0.035f, y + 0.05f, -0.0605f, 0.0008f); }
        On(Mat.Paint, Rgb(60, 64, 70)); Block(-0.12f - hung * 0.25f, 2.005f, -0.115f, 0.12f - hung * 0.25f, 2.065f, -0.06f, 0.008f); On(Mat.Steel, Plated); Strip(V(-hung * 0.2f, 2.035f, -0.12f), V(hung * 0.06f, 2.05f, -0.27f), 0.022f, 0.007f, 0.001f); Strip(V(hung * 0.06f, 2.05f, -0.27f), V(hung * 0.12f, 2.14f, -0.105f), 0.022f, 0.007f, 0.001f); Small("staff", V(0f, 1.2f, -0.0606f), X, Y, 0.3f);
        if (!ground) return;
        // The grid, its bars across the way, and a mat of trodden snow around it
        On(Mat.Steel, Plated); foreach (int s in new[] { -1, 1 }) { Block(s * 0.5f - 0.012f, 0f, -0.82f, s * 0.5f + 0.012f, 0.075f, -0.14f, 0.002f); Block(-0.5f, 0f, -0.48f + s * 0.34f - 0.012f, 0.5f, 0.075f, -0.48f + s * 0.34f + 0.012f, 0.002f); } for (int k = 0; k < 17; k++) Block(-0.49f, 0.04f, -0.785f + 0.038f * k, 0.49f, 0.072f, -0.781f + 0.038f * k); for (int k = 0; k < 8; k++) Block(-0.44f + 0.125f * k, 0.055f, -0.81f, -0.434f + 0.125f * k, 0.071f, -0.15f);
        // A shovel that is needed every morning, and a bucket of grit
        float side = -hung; Vector3 low = V(side * 0.86f, 0.3f, -0.2f), top = V(side * 0.95f, 1.32f, -0.03f); On(Mat.Wood, Oak_); Bar(low, top, 0.0165f, 10); On(Mat.Paint, Rgb(186, 32, 38)); Bar(top - V(0.075f, 0f, 0f), top + V(0.075f, 0f, 0f), 0.0165f, 10); m.BothSides(() => m.Sheet(8, 5, (u, v) => { float a = 2f * u - 1f; return P(low.X + a * 0.21f - side * 0.02f * v, 0.36f - 0.36f * v, -0.19f - 0.07f * v + 0.045f * (1f - a * a)); }, new(0.4f, 0.35f))); On(Mat.Steel, Alu); Strip(V(side * 0.88f - 0.21f, 0.004f, -0.258f), V(side * 0.88f + 0.21f, 0.004f, -0.258f), 0.004f, 0.03f);
        On(Mat.Paint, Rgb(36, 74, 160)); m.BothSides(() => Turned(side * 1.35f, 0f, -0.3f, 18, V(0.105f, 0f), V(0.14f, 0.27f))); Turned(side * 1.35f, 0.26f, -0.3f, 18, V(0.139f, 0f), V(0.147f, 0.004f), V(0.147f, 0.014f), V(0.139f, 0.018f)); On(Mat.Concrete, Rgb(150, 140, 126)); Turned(side * 1.35f, 0.19f, -0.3f, 18, V(0.13f, 0f), V(0.07f, 0.035f), V(0f, 0.05f)); On(Mat.Steel, Plated); Pipe(0.0035f, 6, false, Enumerable.Range(0, 9).Select(k => { float a = k * MathF.PI / 8f; return V(side * 1.35f + MathF.Cos(a) * 0.146f, 0.265f - MathF.Sin(a) * 0.05f, -0.3f - MathF.Sin(a) * 0.135f); }).ToArray());
    }

    static readonly Vector4 Oak_ = Rgb(172, 128, 82, 0.8f);

    void Icicle(Vector3 top, float length) { On(Mat.Paint, Rgb(206, 222, 240, 1.6f)); var d = Vector3.Normalize(new Vector3(0.03f * (R((int)(top.Z * 91f), 1) - 0.5f), -1f, 0f)); m.Lathe(top, d, [new(0.010f + 0.026f * length, 0f), new(0.007f + 0.016f * length, length * 0.45f), new(0f, length)], 5); }

    /// <summary>Snow that lies on something: a cushion with soft sides, so far out both ways and so high.</summary>
    void Lump(Vector3 at, float hx, float hz, float high, float turn = 0f)
    {
        var (mat, tint, split) = (m.Mat, m.Tint, m.Split); On(Mat.Snow, Snowy); m.Split = 0f; float c = MathF.Cos(turn), s = MathF.Sin(turn); int seed = (int)(at.X * 31f + at.Z * 17f);
        m.Sheet(10, 10, (u, v) =>
        {
            float a = 2f * u - 1f, b = 2f * v - 1f, edge = MathF.Pow(MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(a), 5f)) * MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(b), 5f)), 0.42f); float x = a * hx * (1f + 0.03f * MathF.Sin(b * 5f + seed)), z = b * hz * (1f + 0.03f * MathF.Sin(a * 6f + seed));
            return at + new Vector3(x * c - z * s, edge * high * (0.82f + 0.36f * Noise(a * 1.7f + seed, b * 1.7f, 85)), x * s + z * c);
        }, new(hx * 0.8f, hz * 0.8f), Y); (m.Mat, m.Tint, m.Split) = (mat, tint, split);
    }

    // ---- the side of the school ----

    void Yard()
    {
        // Tyres have been here: along the lanes, and into every place. Each track lies a little higher than the last: where two cross at one height they flicker
        int tracks = 0;
        void Track(Func<float, Vector2> way, float aside, int steps, float wide, float dark)
        {
            float over = 0.010f + 0.0014f * (tracks < 8 ? tracks : 8 + (tracks - 8) % 12); tracks++; On(Mat.Snow); m.Split = 0f; Vector2 To(float t) { t = Math.Clamp(t, 0.012f, 0.988f); return Vector2.Normalize(way(t + 0.01f) - way(t - 0.01f)); } Vector2 P(float t) { var d = To(t); return way(t) + new Vector2(-d.Y, d.X) * aside; }
            (Vector2 at, Vector2 to)[] line = Enumerable.Range(0, steps + 1).Select(k => { float t = k / (float)steps; return (P(t), To(t)); }).ToArray(); float[] off = [-0.9f, -0.42f, 0.42f, 0.9f];
            (Model.Corner, Vector4) C(int k, int o)
            {
                var (at, to) = line[k]; float x = at.X - to.Y * off[o] * wide, z = at.Y + to.X * off[o] * wide, edge = MathF.Min(1f, MathF.Min(k, steps - k) / 2f), away = MathF.Max(0f, x - WX); var ground = Ground(x, z); var worn = Vector4.Lerp(ground, new Vector4(0.125f, 0.140f, 0.165f, 2.2f), (o is 1 or 2 ? 1f : 0f) * edge * dark * (0.55f + 0.45f * Noise(x * 0.7f, z * 0.7f, 53)));
                return (new(At(x, z, over + 0.0004f * away), Up(x, z), new Vector2(x, z) / 2.6f), worn);
            }
            for (int k = 0; k < steps; k++) for (int o = 0; o < 3; o++) Tinted(Y, C(k, o), C(k, o + 1), C(k + 1, o + 1), C(k + 1, o));
        }
        void Car2(Func<float, Vector2> way, int steps, float dark) { foreach (float o in new[] { -0.74f, 0.74f }) Track(way, o, steps, 0.21f, dark); }
        static Vector2 Bend(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) { t = Math.Clamp(t, 0f, 1f); float s = 1f - t; return a * (s * s * s) + b * (3f * s * s * t) + c * (3f * s * t * t) + d * (t * t * t); }
        foreach (float o in new[] { -2.1f, 1.9f }) { Car2(t => new(Lane + o + 0.35f * MathF.Sin(t * 31f + o), -330f + 660f * t), 190, 0.8f); Car2(t => new(Lane + o + 0.5f * MathF.Sin(t * 23f + o * 2f), -330f + 660f * t), 190, 0.45f); }
        // Two rows of places. The snow lies as high as each has stood there long. Across from the hall the buses wait
        (int kind, Vector4 paint)[] all = [(0, Rgb(150, 20, 28)), (1, Rgb(34, 66, 110)), (2, Rgb(188, 192, 198)), (0, Rgb(40, 44, 50)), (1, Rgb(214, 216, 220)), (0, Rgb(28, 84, 74)), (2, Rgb(70, 74, 82)), (1, Rgb(176, 120, 30)), (0, Rgb(196, 200, 206)), (2, Rgb(118, 26, 32)), (1, Rgb(52, 56, 64)), (0, Rgb(44, 74, 130)), (0, Rgb(210, 212, 214)), (1, Rgb(96, 30, 60))]; int number = 0;
        foreach (int row in new[] { 0, 1 }) for (int k = 0; k < 34; k++)
        {
            float z = -49.5f + k * 3f, x = row == 0 ? ParkFrom + 3.1f : ParkTo - 3.1f; int seed = row * 50 + k; if (R(seed, 95) > (MathF.Abs(z) < 24f ? 0.62f : 0.40f) || row == 1 && z > -29f && z < 26f) continue; var (kind, paint) = all[number++ % all.Length]; bool nose = R(seed, 96) < 0.6f; float yaw = (row == 0 ? 1f : -1f) * (nose ? 1f : -1f) * MathF.PI / 2f + 0.06f * (R(seed, 97) - 0.5f);
            Car(new(x + 0.4f * (R(seed, 98) - 0.5f), Low - 0.03f, z), yaw, kind, paint, R(seed, 99), number == 5); int way = R(seed, 104) < 0.5f ? -1 : 1; float line = Lane + (row == 0 ? -2.1f : 1.9f); Car2(t => Bend(new(line, z + way * 9.5f), new(line, z + way * 3f), new(line + (x - line) * 0.45f, z), new(x, z), t), 12, 0.85f); if (R(seed, 105) < 0.5f) Car2(t => Bend(new(line, z - way * 8f), new(line, z - way * 2.4f), new(line + (x - line) * 0.5f, z + 0.15f), new(x, z), t), 12, 0.55f);
        }
        foreach (float z in new[] { -21.4f, -9.4f, 2.6f }) { In(Turn(180f) * Move(ParkTo - 1.9f, Low - 0.03f, z), () => Bus((int)z)); Car2(t => Bend(new(Lane + 1.9f, z - 24f), new(Lane + 2.4f, z - 13f), new(ParkTo - 1.9f, z - 12f), new(ParkTo - 1.9f, z - 3f), t), 16, 0.6f); }
        // Lamps on tall masts, an arm to each side
        foreach (float z in new[] { -44f, -15f, 15f, 44f })
        {
            var foot = new Vector3(Lane, Low, z); On(Mat.Concrete, Rgb(150, 152, 156)); m.Lathe(foot, Y, [new(0.34f, 0f), new(0.32f, 0.62f), new(0.26f, 0.7f), new(0f, 0.7f)], 12); Lump(foot + Y * 0.7f, 0.24f, 0.24f, 0.12f); On(Mat.Paint, Rgb(56, 60, 66)); m.Split = 0f; m.Tube([foot + Y * 0.6f, foot + Y * 4f, foot + Y * 8.2f], 0.075f, 9);
            foreach (int s in Two)
            {
                m.Tube([foot + Y * 7.9f, foot + new Vector3(s * 0.5f, 8.45f, 0f), foot + new Vector3(s * 1.4f, 8.65f, 0f), foot + new Vector3(s * 2.0f, 8.66f, 0f)], 0.045f, 7, false, true); var head = foot + new Vector3(s * 2.25f, 8.6f, 0f); On(Mat.Paint, Rgb(56, 60, 66)); m.Oriented(head, X, Y, Z, new(0.42f, 0.07f, 0.17f), 0.05f); Lump(head + Y * 0.07f, 0.4f, 0.16f, 0.12f);
                m.Shining(Warm, 1.9f); m.Oriented(head - Y * 0.075f, X, Y, Z, new(0.32f, 0.02f, 0.12f), 0.01f); m.Halo(head - Y * 0.12f, 3.4f, Warm, 0.42f); lamps.Add(Lamp.Spot(zone, head - Y * 0.12f, -Y, 42f, 84f, L(Warm, 230f), 0.12f)); On(Mat.Paint, Rgb(56, 60, 66));
            }
            m.Split = Split;
        }
        // The way to the school's door: hedges under snow, low lamps, benches
        foreach (int s in Two) { for (int k = 0; k < 3; k++) { var at = At(ParkTo + 3.2f + k * 2.7f, Door + s * 3.6f, 0f); On(Mat.Leaf, Vector4.One); Lump(at - Y * 0.1f, 1.15f, 0.5f, 0.95f); } foreach (float x in new[] { ParkTo + 1.9f, ParkTo + 7.8f }) { var foot = At(x, Door + s * 2.75f, -0.2f); On(Mat.Paint, Rgb(46, 50, 56)); m.Split = 0f; m.Lathe(foot, Y, [new(0.075f, 0f), new(0.05f, 0.5f), new(0.045f, 2.9f), new(0.13f, 2.98f), new(0.13f, 3.02f), new(0f, 3.02f)], 10); m.Shining(Lit, 1.7f); m.Ball(foot + Y * 3.2f, 0.2f, 14, 9); Lump(foot + Y * 3.34f, 0.14f, 0.14f, 0.12f); m.Halo(foot + Y * 3.2f, 1.9f, Lit, 0.4f); lamps.Add(Lamp.Bulb(zone, foot + Y * 3.2f, 0.2f, L(Lit, 46f))); } }
        // A flag that nobody has taken in, and the tree with its lights
        var pole = At(66f, 33.5f, -0.2f); On(Mat.Paint, Rgb(214, 218, 222, 1.4f)); m.Split = 0f; m.Lathe(pole, Y, [new(0.075f, 0f), new(0.04f, 11.6f), new(0f, 11.62f)], 10); On(Mat.Paint, Rgb(214, 172, 70, 1.6f)); m.Ball(pole + Y * 11.72f, 0.1f, 12, 8); foreach (int band in new[] { 0, 1, 2 }) { On(Mat.Cloth, band == 1 ? Rgb(236, 238, 240) : Rgb(38, 62, 150)); m.BothSides(() => m.Sheet(16, 3, (u, v) => { float w = u * 2.9f, h = (band + v) / 3f * 1.75f; return pole + new Vector3(0.12f * MathF.Sin(w * 2.6f + h) * w * 0.5f, 11.4f - h - 0.10f * w * w + 0.06f * MathF.Sin(w * 3f), 0.05f + w * 0.93f); }, new(3f, 0.6f))); } lamps.Add(Lamp.Spot(zone, pole + new Vector3(-1.2f, 0.5f, 0.6f), new(0.1f, 1f, 0.05f), 8f, 22f, L(Bright, 160f), 0.06f));
        LitTree(At(66.8f, 3.4f, -0.2f), 13.4f);
        for (int k = 0; k < 17; k++) { float z = -84f + k * 9.6f + 3f * R(k, 101), x = 65f + 4.5f * R(k, 102); if (MathF.Abs(z - Door) < 7f || z is > -3f and < 9f || MathF.Abs(z - 33.5f) < 4f) continue; if (k % 4 == 1) Card("bush", At(x - 1f, z, -0.25f), 3.0f, 1.45f, 2, k); else if (k % 4 == 3) Spruce(At(x, z, -0.25f), 9f + 5f * R(k, 103), true, 500 + k); else Card("birch", At(x, z, -0.2f), 6f + 1.8f * R(k, 103), 12f + 3.6f * R(k, 103), 3, k); }
    }

    /// <summary>A spruce as tall as the school, a string of coloured lamps around it and a star at its top.</summary>
    void LitTree(Vector3 foot, float tall)
    {
        Spruce(foot, tall, true, 777); Vector4[] colors = [Rgb(255, 60, 40), Rgb(255, 190, 70), Rgb(70, 230, 110), Rgb(80, 140, 255), Rgb(255, 214, 150)]; const int all = 150; float reach = tall * (0.195f + 0.05f * R(777, 190)); m.Split = 0f;
        for (int k = 0; k < all; k++) { float t = 1f - MathF.Pow(1f - (k + 0.5f) / all, 0.62f), a = k * 0.83f, y = 1.2f + (tall - 1.7f) * t, r = reach * (0.05f + 0.93f * MathF.Pow(1f - t, 0.9f)) * (0.86f + 0.12f * R(k, 67)); var at = foot + new Vector3(MathF.Cos(a) * r, y - r * 0.12f, MathF.Sin(a) * r); var c = colors[k % 5]; m.Shining(c, 1.8f, k % 7 == 0 ? Shine.Blink : Shine.Steady, k * 0.37f); m.Ball(at, 0.055f, 6, 4); m.Halo(at, 0.62f, c, 0.5f, k % 7 == 0 ? Shine.Blink : Shine.Steady, k * 0.37f); if (k % 9 == 4) lamps.Add(Lamp.Bulb(zone, at + new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)) * 0.3f, 0.07f, L(c, 60f))); }
        var top = foot + Y * (tall + 0.25f); foreach (float turn in new[] { 0f, MathF.PI / 2f }) { var right = new Vector3(MathF.Sin(turn), 0f, MathF.Cos(turn)); m.BothSides(() => m.Raise(Outline.Shape(Outline.Star(5, 0.55f, 0.23f, MathF.PI / 2f)), top - Vector3.Cross(right, Y) * 0.02f, right, Y, 1f, 0.04f, () => m.Shining(Rgb(255, 224, 130), 1.9f), () => m.Shining(Rgb(255, 224, 130), 1.6f))); } m.Halo(top, 2.6f, Rgb(255, 214, 120), 0.6f); lamps.Add(Lamp.Bulb(zone, top + Y * 0.6f, 0.2f, L(Rgb(255, 214, 130), 40f))); m.Split = Split;
    }

    /// <summary>A yellow school bus, its nose towards the user, 10.6 long.</summary>
    void Bus(int seed)
    {
        var yellow = Rgb(238, 166, 16, 1.4f); m.Split = 0f; On(Mat.Paint, yellow); Vector2[] shape = [V(-1.21f, 0.74f), V(1.21f, 0.74f), V(1.21f, 2.42f), V(1.15f, 2.68f), V(0.98f, 2.87f), V(0.6f, 2.98f), V(0f, 3.02f), V(-0.6f, 2.98f), V(-0.98f, 2.87f), V(-1.15f, 2.68f), V(-1.21f, 2.42f)]; m.Split = 2.4f; Upright(shape, -3.65f, 5.2f, 0.05f); m.Split = 0f;
        Cut([V(-0.98f, 0.72f), V(0.98f, 0.72f), V(0.98f, 1.42f), V(0.86f, 1.56f), V(-0.86f, 1.56f), V(-0.98f, 1.42f)], P(0f, 0f, 0f), D(X), D(Y), -D(Z), 3.6f, 5.2f, 0.09f, true, true); foreach (int s in Two) { Cut([V(4.9f, 0.62f), V(4.86f, 0.92f), V(4.6f, 1.14f), V(4.2f, 1.14f), V(3.94f, 0.92f), V(3.86f, 0.62f)], P(s * 1.0f, 0f, 0f), -D(Z), D(Y), D(X) * s, -0.1f, 0.16f, 0.03f, true, true); }
        // Panes, each in its frame; one can see that the driver has gone home
        var pane = Rgb(16, 20, 26, 1.9f); On(Mat.Paint, pane); foreach (int s in Two) { for (int k = 0; k < 11; k++) { float z = -2.75f + k * 0.725f; Block(s * 1.212f, 1.82f, z, s * 1.216f, 2.42f, z + 0.63f, 0f, Side.Left | Side.Right); } Block(s * 1.212f, 1.7f, -3.55f, s * 1.216f, 2.46f, -2.88f, 0f, Side.Left | Side.Right); }
        Block(-1.02f, 1.68f, -3.668f, 1.02f, 2.48f, -3.65f, 0f, Side.Back); In(Turn(180f), () => { foreach (int s in Two) Block(s * 0.62f - 0.34f, 1.75f, -5.216f, s * 0.62f + 0.34f, 2.42f, -5.2f, 0f, Side.Back); Block(-0.2f, 1.2f, -5.216f, 0.2f, 2.42f, -5.2f, 0f, Side.Back); });
        On(Mat.Paint, Rgb(20, 21, 24, 0.8f)); foreach (int s in Two) foreach (float y in new[] { 0.98f, 1.3f, 1.62f }) Block(s * 1.21f - 0.008f, y - 0.022f, -3.6f, s * 1.21f + 0.016f, y + 0.022f, 5.18f, 0.004f); Block(-0.016f, 1.68f, -3.68f, 0.016f, 2.48f, -3.66f); Block(-1.18f, 0.5f, -5.42f, 1.18f, 0.76f, -5.24f, 0.03f); Block(-1.18f, 0.5f, 5.2f, 1.18f, 0.74f, 5.34f, 0.03f); Block(-0.7f, 0.86f, -5.215f, 0.7f, 1.38f, -5.2f, 0.004f); On(Mat.Steel, Plated); for (int k = 0; k < 7; k++) Block(-0.66f, 0.9f + 0.068f * k, -5.228f, 0.66f, 0.925f + 0.068f * k, -5.214f);
        foreach (int s in Two) foreach (float z in new[] { -4.4f, 3.2f }) { On(Mat.Rubber, Rgb(24, 25, 28)); Turned(V(s * 0.86f, 0.5f, z), X * s, 22, V(0.5f, 0f), V(0.5f, 0.24f), V(0.46f, 0.29f), V(0.3f, 0.295f)); On(Mat.Paint, Rgb(198, 200, 204)); Turned(V(s * 1.13f, 0.5f, z), X * s, 16, V(0.3f, 0.02f), V(0.26f, -0.02f), V(0.13f, -0.02f), V(0.11f, 0.05f), V(0f, 0.055f)); On(Mat.Paint, Rgb(12, 13, 15, 0.2f)); if (z > 0f) Turned(V(s * 1.212f, 0.56f, z), X * s, 22, V(0.62f, 0f), V(0f, 0.002f)); }
        // Its name at both ends, lamps in their corners, mirrors on long arms, the sign that stops everybody
        foreach (int end in Two) In(Turn(end > 0 ? 0f : 180f), () =>
        {
            float z = end > 0 ? -3.67f : -5.22f; On(Mat.Paint, yellow); Panel(0f, 2.72f, 1.5f, 0.24f, 0.03f, z - 0.03f, z + 0.06f, 0.01f); var words = Outline.Text("SCHOOL BUS", "BarlowBold", 0.02f, 3); float size = 0.17f; m.Raise(words, P(-words.Size.X * size / 2f, 2.665f, z - 0.031f), D(X), D(Y), size, 0.004f, () => On(Mat.Paint, Black), () => On(Mat.Paint, Black)); foreach (int s in Two) { foreach (var (x, c) in new[] { (0.93f, Rgb(200, 20, 20, 1.6f)), (1.09f, Rgb(240, 150, 20, 1.6f)) }) { On(Mat.Paint, Black); Turned(V(s * (x - 0.03f), 2.66f, z + 0.03f), -Z, 14, V(0.078f, 0f), V(0.078f, 0.05f), V(0f, 0.05f)); On(Mat.Paint, c); Turned(V(s * (x - 0.03f), 2.66f, z - 0.022f), -Z, 14, V(0.062f, 0f), V(0.03f, 0.018f), V(0f, 0.022f)); } }
        });
        foreach (int s in Two) { On(Mat.Paint, Rgb(200, 206, 214, 1.8f)); Turned(V(s * 0.8f, 1.12f, -5.2f), -Z, 18, V(0.12f, 0f), V(0.1f, 0.03f), V(0f, 0.045f)); On(Mat.Paint, Black); Bar(V(s * 1.0f, 1.5f, -4.9f), V(s * 1.32f, 1.95f, -5.1f), 0.014f, 6); Bar(V(s * 1.2f, 2.4f, -3.66f), V(s * 1.42f, 2.3f, -4.0f), 0.014f, 6); Panel(s * 1.42f, 2.05f, 0.22f, 0.5f, 0.03f, -4.05f, -3.98f, 0.015f); m.Ball(P(s * 1.32f, 1.98f, -5.12f), 0.11f, 12, 8); In(Turn(180f), () => { On(Mat.Paint, Rgb(170, 14, 18, 1.6f)); Turned(V(s * 0.98f, 1.35f, -5.21f), -Z, 14, V(0.1f, 0f), V(0.05f, 0.02f), V(0f, 0.024f)); }); }
        On(Mat.Paint, Rgb(196, 24, 28, 1.3f)); In(Turn(-90f) * Move(1.215f, 1.5f, -2.3f), () => { Turned(V(0f, 0f, 0f), -Z, 8, V(0.24f, 0f), V(0.24f, 0f), V(0.24f, 0.03f), V(0f, 0.03f)); });
        m.Split = Split; Lump(P(0f, 2.96f, 0.8f), 1.02f, 4.2f, 0.16f + 0.05f * R(seed, 68)); Lump(P(0f, 1.54f, -4.45f), 0.86f, 0.7f, 0.13f);
    }

    /// <summary>A car, its front along +z before it is turned. Somebody has only just got into the one with its lights on.</summary>
    void Car(Vector3 foot, float yaw, int kind, Vector4 paint, float snow, bool lights)
    {
        float c = MathF.Cos(yaw), s = MathF.Sin(yaw); Vector3 D(float x, float y, float z) => new(x * c + z * s, y, z * c - x * s); Vector3 P(float x, float y, float z) => foot + D(x, y, z); m.Split = 0f;
        // Lengthwise, front to back: how high the body is, how far the glass reaches at its foot and at the roof
        var (length, wide, line, glass, roof) = kind switch
        {
            0 => (4.45f, 0.89f, new Vector2[] { new(0f, 0.62f), new(0.05f, 0.74f), new(0.24f, 0.90f), new(0.34f, 0.96f), new(0.70f, 0.98f), new(0.84f, 0.99f), new(0.97f, 0.93f), new(1f, 0.78f) }, new Vector2(0.27f, 0.84f), new Vector3(0.41f, 0.68f, 1.42f)),      // a saloon
            1 => (4.05f, 0.88f, [new(0f, 0.64f), new(0.05f, 0.78f), new(0.22f, 0.94f), new(0.31f, 1.0f), new(0.75f, 1.02f), new(0.95f, 1.02f), new(0.99f, 0.96f), new(1f, 0.82f)], new Vector2(0.24f, 0.975f), new Vector3(0.40f, 0.88f, 1.50f)),       // a hatchback
            _ => (4.75f, 0.95f, [new(0f, 0.78f), new(0.04f, 0.94f), new(0.22f, 1.08f), new(0.28f, 1.14f), new(0.75f, 1.16f), new(0.96f, 1.16f), new(0.99f, 1.10f), new(1f, 0.92f)], new Vector2(0.245f, 0.985f), new Vector3(0.36f, 0.93f, 1.80f)),    // a tall one
        };
        float Line(float t) { for (int i = 0; i + 1 < line.Length; i++) if (t <= line[i + 1].X) return line[i].Y + (line[i + 1].Y - line[i].Y) * (t - line[i].X) / (line[i + 1].X - line[i].X); return line[^1].Y; }
        float Wide(float t) => wide * (1f - 0.13f * MathF.Pow(MathF.Abs(2f * t - 1f), 5f)); float Z(float t) => length * (0.5f - t); float bottom = kind == 2 ? 0.34f : 0.24f;
        On(Mat.Paint, paint with { W = 1.5f }); m.Sheet(18, 26, (u, v) =>
        {
            // Around: one sill, over the top, the other sill. Both ends close in the last bit
            float end = MathF.Min(v, 1f - v), k = MathF.Min(1f, end / 0.045f), round = MathF.Sqrt(1f - (1f - k) * (1f - k)), a = MathF.PI * u, cs = MathF.Cos(a), sn = MathF.Sin(a); float t = v < 0.045f ? 0.018f * (1f - round) + 0f : v > 0.955f ? 1f - 0.018f * (1f - round) : (v - 0.045f) / 0.91f; float top = Line(t), low = bottom + 0.16f * (1f - round), high = low + (top - low) * (0.35f + 0.65f * round);
            float x = Wide(t) * (0.35f + 0.65f * round) * MathF.Sign(cs) * MathF.Pow(MathF.Abs(cs), 0.16f), y = low + (high - low) * MathF.Pow(MathF.Max(0f, sn), 0.30f); x *= 1f - 0.05f * MathF.Pow((y - bottom) / 1.2f, 2f); return P(x, y, Z(t));
        }, new(3f, 4f));
        // Glass all around, and the roof on its posts
        float belt = Line(0.5f) - 0.02f; Vector3 Cabin(float u, float v, float grow) { float a = MathF.PI * u, cs = MathF.Cos(a), sn = MathF.Sin(a), up = MathF.Pow(MathF.Max(0f, sn), 0.34f), t = MathF.Min(1f, up * 1.0f); float from = glass.X + (roof.X - glass.X) * t, to = glass.Y + (roof.Y - glass.Y) * t; float x = (wide * 0.93f + (wide * 0.70f - wide * 0.93f) * t + grow) * MathF.Sign(cs) * MathF.Pow(MathF.Abs(cs), 0.16f); return P(x, belt + (roof.Z - belt + grow) * up, Z(from + (to - from) * v)); }
        On(Mat.Paint, Rgb(16, 20, 26, 1.9f)); m.Sheet(16, 1, (u, v) => Cabin(u, v, 0f), new(1f, 1f)); foreach (float end in new[] { 0f, 1f }) m.Sheet(16, 1, (u, v) => { var p = Cabin(u, end, 0f); var flat = Cabin(1f - u, end, 0f); return Vector3.Lerp(p, (p + flat) / 2f, v); }, new(1f, 1f), D(0f, 0f, end == 0f ? 1f : -1f));
        On(Mat.Paint, paint with { W = 1.5f }); foreach (float t in new[] { 0.04f, 0.47f, 0.93f }) m.Sheet(16, 1, (u, v) => Cabin(u, t - 0.018f + 0.036f * v, 0.008f), new(1f, 1f)); m.Sheet(8, 1, (u, v) => Cabin(0.30f + 0.40f * u, 0.03f + 0.94f * v, 0.009f), new(1f, 1f));
        // Wheels in dark arches, bumpers, lamps, a number plate, mirrors
        foreach (int side in new[] { -1, 1 }) foreach (float t in new[] { 0.185f, 0.80f }) { float r = kind == 2 ? 0.37f : 0.32f; On(Mat.Paint, Rgb(12, 13, 15, 0.2f)); m.Lathe(P(side * (wide - 0.012f), r + 0.03f, Z(t)), D(side, 0f, 0f), [new(r + 0.075f, 0f), new(0f, 0.004f)], 18); m.Lathe(P(side * (wide - 0.20f), r, Z(t)), D(side, 0f, 0f), [new(r, 0f), new(r, 0.16f), new(r - 0.03f, 0.2f), new(r * 0.68f, 0.205f)], 18); On(Mat.Paint, Rgb(150, 154, 160, 1.4f)); m.Lathe(P(side * (wide - 0.012f), r, Z(t)), D(side, 0f, 0f), [new(r * 0.68f, 0.018f), new(r * 0.6f, -0.004f), new(r * 0.2f, 0.004f), new(r * 0.16f, 0.018f), new(0f, 0.02f)], 14); }
        On(Mat.Paint, Rgb(20, 21, 24, 0.5f)); m.Oriented(P(0f, bottom + 0.10f, length / 2f - 0.01f), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(wide * 0.72f, 0.08f, 0.03f), 0.02f); m.Oriented(P(0f, bottom + 0.10f, -length / 2f + 0.01f), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(wide * 0.72f, 0.08f, 0.03f), 0.02f); foreach (int side in new[] { -1, 1 }) m.Oriented(P(side * (wide + 0.07f), belt + 0.05f, Z(glass.X + 0.085f)), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(0.08f, 0.06f, 0.035f), 0.025f);
        On(Mat.Paint, White); foreach (int e in new[] { -1, 1 }) m.Oriented(P(0f, bottom + 0.27f, e * (length / 2f + 0.004f)), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(0.24f, 0.055f, 0.006f));
        foreach (int side in new[] { -1, 1 })
        {
            float y = Line(0.02f) - 0.05f; if (lights) { m.Shining(Bright, 2.2f); m.Oriented(P(side * wide * 0.66f, y, length / 2f - 0.05f), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(0.15f, 0.055f, 0.045f), 0.02f); m.Halo(P(side * wide * 0.66f, y, length / 2f + 0.05f), 0.8f, Bright, 0.8f, Shine.Steady, 0f, D(0f, 0f, 1f)); lamps.Add(Lamp.Spot(zone, P(side * wide * 0.66f, y, length / 2f + 0.1f), D(0f, -0.12f, 1f), 12f, 34f, L(Bright, 60f), 0.06f)); m.Shining(Rgb(255, 26, 20), 1.3f); m.Halo(P(side * wide * 0.7f, Line(0.98f) - 0.1f, -length / 2f - 0.05f), 0.5f, Rgb(255, 30, 24), 0.5f, Shine.Steady, 0f, D(0f, 0f, -1f)); }
            else { On(Mat.Paint, Rgb(196, 204, 214, 1.7f)); m.Oriented(P(side * wide * 0.66f, y, length / 2f - 0.05f), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(0.15f, 0.055f, 0.045f), 0.02f); On(Mat.Paint, Rgb(140, 14, 18, 1.6f)); }
            m.Oriented(P(side * wide * 0.72f, Line(0.98f) - 0.1f, -length / 2f + 0.03f), D(1f, 0f, 0f), Y, D(0f, 0f, 1f), new(0.12f, 0.06f, 0.04f), 0.02f);
        }
        // Snow: on the roof, the bonnet, the boot; the glass wiped or not
        if (lights) snow = 0.05f; float deep = 0.05f + 0.17f * snow; Lump(P(0f, roof.Z - 0.012f, Z((roof.X + roof.Y) / 2f)), wide * 0.66f, length * (roof.Y - roof.X) * 0.5f, deep, -yaw);
        if (snow > 0.12f) { Lump(P(0f, Line(0.14f) - 0.03f, Z(0.14f)), wide * 0.78f, length * 0.115f, deep * 0.75f, -yaw); if (kind == 0) Lump(P(0f, Line(0.91f) - 0.02f, Z(0.905f)), wide * 0.78f, length * 0.075f, deep * 0.8f, -yaw); }
        if (snow > 0.45f) { On(Mat.Snow, Snowy); m.Sheet(8, 4, (u, v) => { float x = (2f * u - 1f) * wide * (0.80f - 0.14f * v), t = glass.X + 0.008f + (roof.X - glass.X - 0.012f) * v; return P(x, belt + (roof.Z - belt) * v * 0.97f + 0.05f + 0.015f * MathF.Sin(u * 9f), Z(t) + 0.03f); }, new(1f, 1f), D(0f, 1f, 1f)); }
        m.Split = Split;
    }

    /// <summary>A house with a steep roof under snow, its gable to the street. Some windows are lit.</summary>
    void House(Vector3 foot, float yaw, float w, float d, float walls, Vector4 color, int seed, bool brick = false)
    {
        float c = MathF.Cos(yaw), s = MathF.Sin(yaw); Vector3 D(float x, float y, float z) => new(x * c + z * s, y, z * c - x * s); Vector3 P(float x, float y, float z) => foot + D(x, y, z); Vector3 R1 = D(1f, 0f, 0f), F = D(0f, 0f, 1f); float hw = w / 2f, hd = d / 2f, rise = hw * (0.95f + 0.25f * R(seed, 1)), top = walls + rise; m.Split = 3f;
        // Boards one above the other, or plaster
        On(Mat.Paint, color); foreach (int e in new[] { -1, 1 }) { m.Flat(P(e * hw, -1f, -hd), P(e * hw, -1f, hd), P(e * hw, walls, hd), P(e * hw, walls, -hd), R1 * e); var n = F * e; m.Flat(P(-hw, -1f, e * hd), P(hw, -1f, e * hd), P(hw, walls, e * hd), P(-hw, walls, e * hd), n); m.Three(new(P(-hw, walls, e * hd), n, default), new(P(hw, walls, e * hd), n, new(w, 0f)), new(P(0f, top, e * hd), n, new(hw, rise)), n); }
        m.Split = 0f; if (!brick) { On(Mat.Paint, Dim(color, 0.62f)); for (float y = 0.3f; y < walls; y += 0.32f) { m.Oriented(P(0f, y, hd + 0.006f), R1, Y, F, new(hw, 0.018f, 0.01f), 0f, Model.Side.Front | Model.Side.Bottom); foreach (int e in new[] { -1, 1 }) m.Oriented(P(e * (hw + 0.006f), y, 0f), R1, Y, F, new(0.01f, 0.018f, hd), 0f, Model.Side.Left | Model.Side.Right | Model.Side.Bottom); } }
        On(Mat.Paint, White); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) m.Oriented(P(a * hw, walls / 2f - 0.4f, b * hd), R1, Y, F, new(0.09f, walls / 2f + 0.4f, 0.09f));
        // Snow on the roof, thick and round at its edges
        foreach (int e in new[] { -1, 1 })
        {
            var along = Vector3.Normalize(D(e * hw, -rise, 0f)); var up = Vector3.Normalize(D(e * rise, hw, 0f)); float slope = MathF.Sqrt(hw * hw + rise * rise) + 0.5f; Vector3 ridge = P(0f, top + 0.06f, 0f); On(Mat.Paint, Rgb(62, 50, 46)); m.Oriented(ridge + along * (slope / 2f) + up * 0.02f, along, up, F, new(slope / 2f, 0.07f, hd + 0.45f)); On(Mat.Snow, Snowy);
            Vector2[] line = [new(0f, 0.36f), new(slope * 0.3f, 0.34f), new(slope * 0.6f, 0.33f), new(slope * 0.88f, 0.33f), new(slope * 0.985f, 0.25f), new(slope + 0.06f, 0.10f), new(slope - 0.02f, 0.02f)];
            m.Sheet(14, line.Length - 1, (u, v) => { float k = v * (line.Length - 1); int i = Math.Min((int)k, line.Length - 2); var p = Vector2.Lerp(line[i], line[i + 1], k - i); float z = (2f * u - 1f) * (hd + 0.42f), edge = MathF.Pow(MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(2f * u - 1f), 9f)), 0.5f); return ridge + along * p.X + up * (0.07f + p.Y * edge * (0.85f + 0.3f * Noise(z * 0.7f + seed, p.X, 87))) + F * z; }, new(d / 2.6f, slope / 2.6f), up);
        }
        void Window(Vector3 at, Vector3 right, Vector3 n, float ww, float hh, bool lit)
        {
            if (lit) { m.Shining(Lit, 0.62f + 0.5f * R((int)(at.X * 7f + at.Y * 13f + at.Z * 3f), 5)); m.Oriented(at, right, Y, n, new(ww / 2f, hh / 2f, 0.02f), 0f, Model.Side.Front); m.Halo(at + n * 0.1f, 1.5f, Lit, 0.16f, Shine.Steady, 0f, n); lamps.Add(Lamp.Panel(zone, at + n * 0.14f, right * (ww / 2f), Vector3.Cross(n, right) * (hh / 2f), L(Lit, 1.7f))); int look = (int)(at.X * 11f + at.Y * 5f + at.Z * 7f); m.Shining(R(look, 6) < 0.5f ? Rgb(226, 150, 92) : Rgb(236, 176, 112), 0.50f); foreach (int e in new[] { -1, 1 }) { float half = ww * (0.10f + 0.07f * R(look, 7)); m.Oriented(at + right * (e * (ww / 2f - half)) + n * 0.022f, right, Y, n, new(half, hh / 2f, 0.002f), 0f, Model.Side.Front); } if (R(look, 8) < 0.45f) m.Oriented(at + Y * (hh * 0.40f) + n * 0.024f, right, Y, n, new(ww / 2f, hh * 0.10f, 0.002f), 0f, Model.Side.Front); } else { On(Mat.Paint, Rgb(18, 24, 36, 1.8f)); m.Oriented(at, right, Y, n, new(ww / 2f, hh / 2f, 0.02f), 0f, Model.Side.Front); }
            On(Mat.Paint, White); foreach (int e in new[] { -1, 1 }) { m.Oriented(at + right * (e * (ww / 2f + 0.05f)), right, Y, n, new(0.06f, hh / 2f + 0.1f, 0.05f)); m.Oriented(at + Y * (e * (hh / 2f + 0.05f)), right, Y, n, new(ww / 2f + 0.1f, 0.06f, 0.05f)); } m.Oriented(at, right, Y, n, new(0.022f, hh / 2f, 0.035f)); m.Oriented(at + Y * hh * 0.12f, right, Y, n, new(ww / 2f, 0.022f, 0.035f)); Lump(at - Y * (hh / 2f - 0.01f) + n * 0.09f, ww / 2f, 0.05f, 0.05f, MathF.Atan2(right.Z, right.X));
        }
        int floors = walls > 4f ? 2 : 1; foreach (int e in new[] { -1, 1 }) { var n = F * e; var right = Right(n); for (int f = 0; f < floors; f++) foreach (float x in w > 7f ? new[] { -0.3f, 0.3f } : new[] { 0.24f }) Window(P(0f, 1.45f + f * 2.7f, 0f) + right * (x * w) + n * (hd + 0.02f), right, n, 1.15f, 1.3f, R(seed, 10 + f * 4 + (int)(x * 10f) + e) < 0.62f); Window(P(0f, walls + rise * 0.34f, 0f) + n * (hd + 0.02f), right, n, 0.8f, 0.95f, R(seed, 30 + e) < 0.5f); n = R1 * e; right = Right(n); for (int f = 0; f < floors; f++) foreach (float z in new[] { -0.27f, 0.27f }) Window(P(0f, 1.45f + f * 2.7f, 0f) + right * (z * d) + n * (hw + 0.02f), right, n, 1.15f, 1.3f, R(seed, 40 + f * 4 + (int)(z * 10f) + e) < 0.55f); }
        // The way in, with a lamp beside it; the chimney
        var door = P(w > 7f ? 0f : -0.22f * w, 1.0f, hd + 0.03f); On(Mat.Paint, seed % 2 == 0 ? Rgb(120, 26, 30) : Rgb(26, 70, 60)); m.Oriented(door, R1, Y, F, new(0.46f, 1.02f, 0.04f), 0.01f); On(Mat.Paint, White); foreach (int e in new[] { -1, 1 }) m.Oriented(door + R1 * (e * 0.52f), R1, Y, F, new(0.06f, 1.08f, 0.06f)); m.Oriented(door + Y * 1.42f + F * 0.55f, R1, Y, F, new(0.95f, 0.05f, 0.65f)); Lump(door + Y * 1.47f + F * 0.55f, 0.93f, 0.63f, 0.2f, -yaw); m.Shining(Lit, 1.6f); m.Ball(door + R1 * 0.85f + Y * 0.75f + F * 0.12f, 0.07f, 8, 6); m.Halo(door + R1 * 0.85f + Y * 0.75f + F * 0.2f, 0.9f, Lit, 0.45f); lamps.Add(Lamp.Bulb(zone, door + R1 * 0.85f + Y * 0.75f + F * 0.35f, 0.07f, L(Lit, 90f)));
        On(Mat.Concrete, Rgb(118, 62, 52)); var stack = P(-hw * 0.42f, top - 0.25f, -hd * 0.3f); m.Box(stack - new Vector3(0.36f, 1.1f, 0.3f), stack + new Vector3(0.36f, 0.95f, 0.3f), 0.02f); m.Box(stack + new Vector3(-0.42f, 0.8f, -0.36f), stack + new Vector3(0.42f, 0.93f, 0.36f), 0.02f); Lump(stack + Y * 0.95f, 0.36f, 0.3f, 0.16f); m.Split = Split;
    }

    /// <summary>Three floors of brick under a steep roof, a tower in the middle with a clock that goes right, and here and there somebody still at work.</summary>
    void School()
    {
        const float mid = (SX0 + SX1) / 2f, ridge = 17.4f, foot = -1f; var dark = Dim(Brick, 0.86f); m.Split = 0.62f; On(Mat.Block, Brick);
        // Its front with nothing behind windows, sills, bands and pilasters: see Shell
        var off = new List<Vector4>(); void Off_(float z0, float z1, float y0, float y1) => off.Add(new(SZ1 - z1, y0 - foot, SZ1 - z0, y1 - foot)); foreach (var (y0, y1) in new[] { (foot, 0.7f), (4.28f, 4.5f), (8.28f, 8.5f), (SchoolHigh - 0.4f, SchoolHigh) }) Off_(SZ0, SZ1, y0, y1); foreach (float z in new[] { SZ0 + 0.5f, 5.4f, 34.6f, SZ1 - 0.5f }) Off_(z - 0.5f, z + 0.5f, foot, SchoolHigh); Off_(Door - 3.2f, Door + 3.2f, foot, SchoolHigh);
        for (int f = 0; f < 3; f++) for (int k = 0; k < 14; k++) if (k is not (6 or 7)) { float y = 2.55f + 4f * f, z = SZ0 + 2.7f + k * 4.05f; Off_(z - 1.13f, z + 1.13f, y - 1.19f, y + 1.19f); Off_(z - 1.21f, z + 1.21f, y - 1.34f, y - 1.18f); Off_(z - 1.21f, z + 1.21f, y + 1.17f, y + 1.43f); }
        Sheeting(new(SX0, foot, SZ1), -Z * (SZ1 - SZ0), Y * (SchoolHigh - foot), off.ToArray()); m.Split = 3f; m.Flat(new(SX1, foot, SZ0), new(SX1, foot, SZ1), new(SX1, SchoolHigh, SZ1), new(SX1, SchoolHigh, SZ0), X);
        foreach (var (z, f) in new[] { (SZ0, -1f), (SZ1, 1f) }) { m.Flat(new(SX0, foot, z), new(SX1, foot, z), new(SX1, SchoolHigh, z), new(SX0, SchoolHigh, z), Z * f); m.Three(new(new(SX0, SchoolHigh, z), Z * f, default), new(new(SX1, SchoolHigh, z), Z * f, new(6f, 0f)), new(new(mid, ridge, z), Z * f, new(3f, 2f)), Z * f); }
        On(Mat.Concrete, Stone); foreach (var (y0, y1, d) in new[] { (foot, 0.7f, 0.1f), (4.28f, 4.5f, 0.07f), (8.28f, 8.5f, 0.07f), (SchoolHigh - 0.4f, SchoolHigh, 0.32f) }) { m.Box(new(SX0 - d, y0, SZ0 - d), new(SX0, y1, SZ1 + d), 0.01f); m.Box(new(SX1, y0, SZ0 - d), new(SX1 + d, y1, SZ1 + d), 0.01f); foreach (var (z, f) in new[] { (SZ0, -1f), (SZ1, 1f) }) m.Box(new(SX0, y0, z), new(SX1, y1, z + f * d), 0.01f); }
        On(Mat.Block, dark); foreach (float z in new[] { SZ0 + 0.5f, 5.4f, 34.6f, SZ1 - 0.5f }) m.Box(new(SX0 - 0.16f, foot, z - 0.5f), new(SX0, SchoolHigh - 0.4f, z + 0.5f)); m.Split = 0f;
        // Windows in rows, three floors of them
        void Window(Vector3 at, Vector3 n, float w, float h, int seed, bool plain = false)
        {
            var right = Right(n); bool lit = R(seed, 5) < 0.44f; if (lit) { var tone = R(seed, 6) < 0.3f ? Rgb(226, 236, 255) : Lit; m.Shining(tone, 0.62f + 0.4f * R(seed, 7)); m.Oriented(at, right, Y, n, new(w / 2f, h / 2f, 0.02f), 0f, Side.Front); if (!plain) m.Halo(at + n * 0.12f, 2.2f, tone, 0.13f, Shine.Steady, 0f, n); lamps.Add(Lamp.Panel(zone, at + n * 0.16f, right * (w / 2f), Vector3.Cross(n, right) * (h / 2f), L(tone, 1.5f)));
                // Blinds half down, a plant, stars and flakes the little ones have cut from paper
                if (R(seed, 8) < 0.5f) { float down = h * (0.15f + 0.3f * R(seed, 9)); m.Shining(Rgb(232, 178, 116), 0.42f); m.Oriented(at + Y * (h / 2f - down / 2f) + n * 0.022f, right, Y, n, new(w / 2f, down / 2f, 0.002f), 0f, Side.Front); } if (R(seed, 10) < 0.45f) { On(Mat.Paint, Rgb(20, 36, 24)); var pot = at - Y * (h / 2f) + right * (w * (R(seed, 11) - 0.5f) * 0.6f) + n * 0.03f; for (int k = 0; k < 5; k++) m.Beam(pot, pot + right * ((k - 2) * 0.13f) + Y * (0.42f - 0.05f * MathF.Abs(k - 2)), 0.07f, 0.006f, 0f, false); } if (R(seed, 12) < 0.4f) for (int k = 0; k < 4; k++) { On(Mat.Paint, White); m.Raise(Outline.Shape(Outline.Star(6, 0.15f, 0.06f, 0.4f * k)), at + right * (w * (k - 1.5f) * 0.23f) + Y * (0.12f + 0.3f * R(seed + k, 13)) + n * 0.03f, right, Y, 1f, 0.004f, () => On(Mat.Paint, White), () => On(Mat.Paint, White)); } }
            else { On(Mat.Paint, Rgb(18, 24, 36, 1.8f)); m.Oriented(at, right, Y, n, new(w / 2f, h / 2f, 0.02f), 0f, Side.Front); }
            On(Mat.Paint, White); foreach (int e in Two) { m.Oriented(at + right * (e * (w / 2f + 0.03f)), right, Y, n, new(0.05f, h / 2f + 0.06f, 0.06f)); m.Oriented(at + Y * (e * (h / 2f + 0.03f)), right, Y, n, new(w / 2f, 0.05f, 0.06f)); } m.Oriented(at, right, Y, n, new(0.04f, h / 2f, 0.05f)); foreach (float y in new[] { -0.17f, 0.17f }) m.Oriented(at + Y * (h * y), right, Y, n, new(w / 2f, 0.022f, 0.045f)); if (plain) return;
            On(Mat.Concrete, Stone); m.Oriented(at - Y * (h / 2f + 0.16f) + n * 0.05f, right, Y, n, new(w / 2f + 0.16f, 0.08f, 0.13f), 0.01f); m.Oriented(at + Y * (h / 2f + 0.2f), right, Y, n, new(w / 2f + 0.16f, 0.13f, 0.07f), 0.01f); Lump(at - Y * (h / 2f + 0.085f) + n * 0.1f, w / 2f + 0.1f, 0.075f, 0.1f, MathF.Atan2(right.Z, right.X));
        }
        for (int f = 0; f < 3; f++) { float y = 2.55f + 4f * f; for (int k = 0; k < 14; k++) { if (k is 6 or 7) continue; Window(new(SX0 - 0.03f, y, SZ0 + 2.7f + k * 4.05f), -X, 2.1f, 2.2f, 1000 + f * 20 + k); } for (int k = 0; k < 7; k++) Window(new(SX1 + 0.03f, y, SZ0 + 5f + k * 8f), X, 2.1f, 2.2f, 1200 + f * 20 + k); foreach (var (z, n) in new[] { (SZ0 - 0.03f, -Z), (SZ1 + 0.03f, Z) }) foreach (float x in new[] { SX0 + 3.2f, mid, SX1 - 3.2f }) Window(new(x, y, z), n, 1.7f, 2.2f, 1400 + f * 20 + (int)(x + z)); }
        // The roof: snow as thick as a mattress, soft at its edges, with windows that look out of it
        foreach (int e in Two)
        {
            float run = (SX1 - SX0) / 2f + 0.75f; Vector3 Slope(float t, float z, float up) => new(mid + e * run * t, ridge + 0.05f - (ridge - SchoolHigh + 0.45f) * t + up, z); On(Mat.Paint, Rgb(70, 60, 58)); m.Split = 3f; m.Flat(Slope(0f, SZ0 - 0.6f, 0f), Slope(1f, SZ0 - 0.6f, 0f), Slope(1f, SZ1 + 0.6f, 0f), Slope(0f, SZ1 + 0.6f, 0f), -Y); m.Split = 0f; On(Mat.Snow, Snowy);
            m.Sheet(70, 12, (u, v) => { float t = 1.02f * MathF.Pow(v, 0.8f), z = SZ0 - 0.6f + (SZ1 - SZ0 + 1.2f) * u, edge = MathF.Pow(MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(2f * u - 1f), 40f)) * MathF.Max(0f, 1f - MathF.Pow(v, 14f)), 0.5f); return Slope(t, z, 0.02f + edge * (0.40f + 0.16f * (Noise(z * 0.5f, t * 4f + e, 87) - 0.3f))); }, new(22f, 3.4f), Y);
            for (int k = 0; k < 70; k++) Icicle(Slope(0.99f, SZ0 + (SZ1 - SZ0) * R(k, 88 + e), -0.03f), 0.12f + 0.6f * MathF.Pow(R(k, 89), 2.2f));
        }
        foreach (float z in new[] { -2.6f, 7.2f, 32.8f, 42.6f })
        {
            const float x0 = SX0 + 1.0f, high = 15.6f; On(Mat.Paint, Rgb(214, 210, 200, 0.5f)); m.Box(new(x0, 12.4f, z - 1.15f), new(x0 + 4.4f, high, z + 1.15f)); m.Three(new(new(x0, high, z - 1.15f), -X, default), new(new(x0, high, z + 1.15f), -X, new(1f, 0f)), new(new(x0, high + 0.95f, z), -X, new(0.5f, 1f)), -X); Window(new(x0 - 0.03f, 14.35f, z), -X, 1.35f, 1.5f, 1500 + (int)z, true); On(Mat.Snow, Snowy);
            foreach (int e in Two) m.Sheet(8, 5, (u, v) => { float edge = MathF.Pow(MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(2f * u - 1f), 8f)) * MathF.Max(0f, 1f - MathF.Pow(v, 7f)), 0.5f); return new(x0 - 0.3f + 5f * u, high + 0.98f - 1.28f * v + 0.24f * edge, z + e * 1.45f * v); }, new(2f, 0.7f), Y); }
        foreach (float z in new[] { 12.5f, 28.5f, 45f }) { On(Mat.Block, dark); m.Box(new(mid + 0.6f, 16f, z - 0.6f), new(mid + 1.7f, 19.4f, z + 0.6f)); On(Mat.Concrete, Stone); m.Box(new(mid + 0.5f, 19.4f, z - 0.7f), new(mid + 1.8f, 19.6f, z + 0.7f), 0.02f); Lump(new(mid + 1.15f, 19.6f, z), 0.62f, 0.66f, 0.26f); }
        Tower(new(SX0 + 2.4f, 0f, Door));
    }

    /// <summary>Over the school's door. Its clock can be seen from the court, through the windows of the hall.</summary>
    void Tower(Vector3 c)
    {
        const float half = 3.2f, high = 20.4f; m.Split = 0.85f; On(Mat.Block, Dim(Brick, 1.04f)); m.Box(c + new Vector3(-half, -1f, -half), c + new Vector3(half, high, half)); On(Mat.Concrete, Stone); foreach (int a in Two) foreach (int b in Two) for (int k = 0; k < 24; k++) { float w = k % 2 == 0 ? 0.55f : 0.38f, y = 0.1f + k * 0.84f; m.Box(c + new Vector3(a * (half - w), y, b * (half - (0.93f - w))), c + new Vector3(a * (half + 0.045f), y + 0.78f, b * (half + 0.045f))); }
        foreach (float y in new[] { 8.4f, 12.2f, 17.2f, high - 0.3f }) m.Box(c + new Vector3(-half - 0.14f, y, -half - 0.14f), c + new Vector3(half + 0.14f, y + 0.28f, half + 0.14f), 0.02f); m.Split = 0f;
        foreach (var n in new[] { -X, X, Z, -Z })
        {
            // A lit face, twelve strokes, and between two bands above it the openings where the bell hangs
            var right = Right(n); var face = c + n * (half + 0.06f) + Y * 14.85f; m.Shining(Rgb(255, 238, 200), 0.98f); m.Lathe(face, n, [new(1.62f, 0f), new(0f, 0.01f)], 40); On(Mat.Concrete, Stone); m.Lathe(face - n * 0.04f, n, [new(2.0f, 0f), new(1.98f, 0.12f), new(1.85f, 0.18f), new(1.68f, 0.17f), new(1.62f, 0.05f)], 40); for (int k = 0; k < 60; k++) { float a = k * MathF.Tau / 60f; var d = right * MathF.Sin(a) + Y * MathF.Cos(a); bool hour = k % 5 == 0; On(Mat.Paint, Rgb(24, 26, 32)); m.Beam(face + d * (hour ? 1.16f : 1.42f) + n * 0.02f, face + d * 1.52f + n * 0.02f, hour ? 0.1f : 0.03f, 0.012f, 0f, false); }
            m.Halo(face + n * 0.15f, 3.9f, Lit, 0.16f, Shine.Steady, 0f, n); lamps.Add(Lamp.Spot(zone, c + n * (half + 3.4f) + Y * 9f, Vector3.Normalize(-n * 2.2f + Y * 5f), 20f, 48f, L(Warm, 260f), 0.2f));
            foreach (float x in new[] { -1.25f, 1.25f }) { var gap = c + n * (half + 0.02f) + right * x + Y * 18.75f; m.Shining(Rgb(255, 196, 116), 0.72f); m.Oriented(gap, right, Y, n, new(0.72f, 0.95f, 0.01f), 0f, Side.Front); On(Mat.Paint, Rgb(40, 34, 30)); for (int k = 0; k < 5; k++) m.Oriented(gap + Y * (-0.76f + 0.38f * k) + n * 0.04f, right, Vector3.Normalize(Y + n * 0.8f), Vector3.Normalize(n - Y * 0.8f), new(0.72f, 0.07f, 0.015f)); On(Mat.Concrete, Stone); foreach (int e in Two) m.Oriented(gap + right * (e * 0.78f), right, Y, n, new(0.08f, 1.05f, 0.07f)); m.Oriented(gap + Y * 1.05f, right, Y, n, new(0.86f, 0.1f, 0.07f)); m.Oriented(gap - Y * 1.05f + n * 0.05f, right, Y, n, new(0.92f, 0.08f, 0.12f)); }
        }
        // The one that faces the hall goes: the mod turns its hands
        var o = c + new Vector3(-half - 0.1f, 14.85f, 0f); m.Places.Add(("clock tower", o, -X, new(1.6f, 0f, 0f, 0f))); void Hand(string which, float off, float wide, float tail, float reach) { var was = m.Own; string own = $"Hand {which} tower"; m.Pivots[own] = o; m.Own = own; On(Mat.Paint, Rgb(20, 22, 28)); var right = Right(-X); m.Quad(new(o - X * off - right * wide - Y * tail, -X, default), new(o - X * off + right * wide - Y * tail, -X, new(1f, 0f)), new(o - X * off + right * (wide * 0.45f) + Y * reach, -X, new(1f, 1f)), new(o - X * off - right * (wide * 0.45f) + Y * reach, -X, new(0f, 1f)), -X); m.Own = was; } Hand("hour", 0.02f, 0.085f, 0.25f, 0.92f); Hand("minute", 0.05f, 0.06f, 0.3f, 1.4f); On(Mat.Paint, Rgb(20, 22, 28)); m.Lathe(o - X * 0.03f, -X, [new(0.12f, 0f), new(0.1f, 0.06f), new(0f, 0.07f)], 14);
        // A pointed roof under snow, and on its tip, turning with the wind, a duck
        On(Mat.Snow, Snowy); const float reachOut = half + 0.4f, tip = 27.6f; for (int k = 0; k < 4; k++) { float a = k * MathF.PI / 2f; Vector3 P1(float s, float y, float r) => c + new Vector3(MathF.Cos(a) * r - MathF.Sin(a) * s, y, MathF.Sin(a) * r + MathF.Cos(a) * s); m.Sheet(8, 8, (u, v) => { float r = reachOut * (1f - v) + 0.03f, s = (2f * u - 1f) * r; return P1(s, high + 0.05f + (tip - high) * v + 0.12f * MathF.Pow(MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(2f * u - 1f), 6f)), 0.5f) * (1f - v), r); }, new(2.6f, 3f), P1(0f, 0.3f, 1f) - c); }
        for (int k = 0; k < 40; k++) { float t = 4f * R(k, 69), s = (t % 1f * 2f - 1f) * reachOut; var d = (int)t switch { 0 => new Vector3(s, 0f, reachOut), 1 => new(s, 0f, -reachOut), 2 => new(reachOut, 0f, s), _ => new(-reachOut, 0f, s) }; Icicle(c + d * 0.985f + Y * (high + 0.04f), 0.1f + 0.5f * MathF.Pow(R(k, 70), 2f)); }
        var gold = Rgb(226, 180, 66, 1.7f); On(Mat.Paint, gold); m.Rod(c + Y * (tip - 0.2f), c + Y * (tip + 1.0f), 0.05f, 8, true); var body = c + Y * (tip + 1.2f); m.Lathe(body - Z * 0.62f, Z, [new(0f, 0f), new(0.07f, 0.12f), new(0.24f, 0.4f), new(0.27f, 0.62f), new(0.2f, 0.88f), new(0f, 1.0f)], 14); m.Ball(body + new Vector3(0f, 0.34f, 0.3f), 0.19f, 14, 9); m.Lathe(body + new Vector3(0f, 0.32f, 0.44f), Z, [new(0.09f, 0f), new(0.06f, 0.16f), new(0f, 0.2f)], 10); m.Halo(body, 1.2f, gold, 0.1f);
        // Steps, two doors with light behind them, and over them where one is
        var front = c - X * half; In(Stand(new(front.X, 0f, front.Z), X), () =>
        {
            On(Mat.Concrete, Stone); for (int k = 0; k < 4; k++) Block(-2.2f - 0.3f * (3 - k), -1f, -1.2f - 0.34f * (3 - k), 2.2f + 0.3f * (3 - k), 0.02f + 0.14f * k, 0f, 0.01f); foreach (int s in Two) { Block(s * 1.75f - 0.24f, 0.44f, -0.5f, s * 1.75f + 0.24f, 3.9f, 0f, 0.02f); } Block(-2.2f, 3.9f, -0.62f, 2.2f, 4.4f, 0f, 0.03f);
            On(Mat.Paint, Rgb(34, 62, 110, 1.2f)); foreach (int s in Two) { Board(MathF.Min(s * 0.02f, s * 1.46f), 0.44f, MathF.Max(s * 0.02f, s * 1.46f), 3.1f, -0.12f, new Vector4(s * 0.74f - 0.44f, 1.3f, s * 0.74f + 0.44f, 2.85f)); } m.Shining(Lit, 0.95f); foreach (int s in Two) Block(s * 0.74f - 0.44f, 1.3f, -0.08f, s * 0.74f + 0.44f, 2.85f, -0.07f, 0f, Side.Back); Block(-1.48f, 3.2f, -0.08f, 1.48f, 3.84f, -0.07f, 0f, Side.Back); On(Mat.Paint, White); foreach (float x in new[] { -0.74f, 0f, 0.74f }) Block(x - 0.03f, 3.2f, -0.12f, x + 0.03f, 3.84f, -0.07f); Block(-1.5f, 3.1f, -0.13f, 1.5f, 3.2f, -0.06f); On(Mat.Steel, Plated); foreach (int s in Two) Pipe(0.018f, 8, false, V(s * 0.14f, 1.35f, -0.13f), V(s * 0.14f, 1.35f, -0.19f), V(s * 0.14f, 1.8f, -0.19f), V(s * 0.14f, 1.8f, -0.13f));
            var name = Outline.Text("PUCK CITY SCHOOL", "Graduate", 0.03f, 4); const float size = 0.42f; m.Raise(name, P(-name.Size.X * size / 2f, 5.05f, -0.06f), D(X), D(Y), size, 0.06f, () => m.Shining(Rgb(255, 236, 200), 1.2f), () => On(Mat.Paint, Dark));
            foreach (int s in Two) { m.Shining(Lit, 1.7f); m.Ball(P(s * 2.35f, 3.1f, -0.36f), 0.17f, 14, 9); m.Halo(P(s * 2.35f, 3.1f, -0.36f), 1.7f, Lit, 0.4f); lamps.Add(Lamp.Bulb(zone, P(s * 2.35f, 3.1f, -0.4f), 0.17f, L(Lit, 60f))); On(Mat.Paint, Dark); Bar(V(s * 2.35f, 3.1f, 0f), V(s * 2.35f, 3.1f, -0.22f), 0.03f, 8); } Lump(P(0f, 4.4f, -0.3f), 0.3f, 2.15f, 0.22f);
        });
        lamps.Add(Lamp.Panel(zone, front + new Vector3(-0.5f, 2.4f, 0f), Z * -1.4f, Y * 1.0f, L(Lit, 2.6f))); m.Split = Split;
    }

    // ---- the town behind it ----

    static Vector4 Dim(Vector4 c, float k) => new(c.X * k, c.Y * k, c.Z * k, c.W);

    void Village()
    {
        Vector4[] colors = [Rgb(150, 44, 40, 0.5f), Rgb(222, 206, 170, 0.5f), Rgb(74, 98, 116, 0.5f), Rgb(228, 230, 232, 0.5f), Rgb(196, 150, 72, 0.5f), Rgb(96, 118, 88, 0.5f)]; int number = 0;
        // Along the road on both sides of the school, and a second row further off
        foreach (float z in new[] { -128f, -106f, -84f, -63f, 66f, 88f, 109f, 131f }) { int k = number++; House(At(Lane + 15f + 5f * R(k, 111), z + 6f * (R(k, 110) - 0.5f), 0.1f), -MathF.PI / 2f + 0.14f * (R(k, 112) - 0.5f), 7.4f + 2.6f * R(k, 113), 9f + 2f * R(k, 114), R(k, 115) < 0.6f ? 5.6f : 3.1f, colors[k % 6], 200 + k); }
        for (int k = 0; k < 10; k++) { float z = -132f + k * 29f + 9f * (R(k, 120) - 0.5f), x = 108f + 16f * R(k, 121); House(At(x, z, 0.1f), MathF.PI * R(k, 122), 7.6f + 2f * R(k, 123), 9f + 2f * R(k, 124), R(k, 125) < 0.6f ? 5.6f : 3.1f, colors[(k * 2 + 1) % 6], 220 + k); }
        for (int k = 0; k < 64; k++) { float x = 92f + 52f * R(k, 130), z = -140f + 280f * R(k, 131); if (x < 98f && z > SZ0 - 6f && z < SZ1 + 6f) continue; float tall = 11f + 9f * R(k, 132); bool birch = k % 4 == 0; Card(birch ? "birch" : "spruce " + k % 3, At(x, z, -0.2f), 0.5f * tall, tall, 2, k); }
        for (int k = 0; k < 9; k++) { float z = -58f + k * 5.4f + 2f * R(k, 133), x = 73f + 12f * R(k, 134); Card("spruce " + k % 3, At(x, z, -0.2f), 4.5f + 1.6f * R(k, 135), 9f + 3f * R(k, 135), 3, k + 40); }
    }

    // ---- the side of the woods ----

    void Pond()
    {
        // Swept ice, with rings somebody has painted on it
        On(Mat.Paint, Rgb(104, 132, 160, 1.5f)); m.Split = 0f; const int around = 48; float y = Low - 0.03f; Vector3 Rim(int k, float t) { float a = MathF.Tau * k / around; float lo = 0.5f, hi = 1.5f; for (int i = 0; i < 18; i++) { float mid = (lo + hi) / 2f; if (OnPond(PondX + MathF.Cos(a) * PondRX * mid, PondZ + MathF.Sin(a) * PondRZ * mid) < 1.05f) lo = mid; else hi = mid; } return new(PondX + MathF.Cos(a) * PondRX * lo * t, y, PondZ + MathF.Sin(a) * PondRZ * lo * t); }
        for (int k = 0; k < around; k++) for (int r = 0; r < 6; r++) m.Flat(Rim(k, r / 6f), Rim(k + 1, r / 6f), Rim(k + 1, (r + 1f) / 6f), Rim(k, (r + 1f) / 6f), Y);
        On(Mat.Snow, Snowy); const int edge = 110; var shore = Enumerable.Range(0, edge + 1).Select(k => { var a = Rim(0, 1f); float t = MathF.Tau * k / edge, lo = 0.5f, hi = 1.5f; for (int i = 0; i < 18; i++) { float mid = (lo + hi) / 2f; if (OnPond(PondX + MathF.Cos(t) * PondRX * mid, PondZ + MathF.Sin(t) * PondRZ * mid) < 1f) lo = mid; else hi = mid; } _ = a; return (at: new Vector2(PondX + MathF.Cos(t) * PondRX * lo, PondZ + MathF.Sin(t) * PondRZ * lo), o: Vector2.Normalize(new(MathF.Cos(t) / PondRX, MathF.Sin(t) / PondRZ))); }).ToArray(); float[] offs = [-0.30f, -0.05f, 0.12f, 0.45f, 0.95f, 1.6f, 2.5f];
        Vector3 Bank(int k, int j) { var (at, o) = shore[k % edge]; float wave = 0.22f * (Noise(k % edge * 0.31f, 0f, 35) - 0.5f) * (j < 6 ? 1f : 0f); var q = at + o * (offs[j] + wave); float heap = 0.55f + 0.9f * Noise(q.X * 0.5f, q.Y * 0.5f, 31), ground = Height(at.X + o.X * 3.2f, at.Y + o.Y * 3.2f); return new(q.X, j switch { 0 => y - 0.03f, 1 => y + 0.02f, 2 => y + 0.14f * heap, 3 => y + 0.34f * heap, 4 => y + 0.42f * heap, 5 => (y + 0.36f * heap + ground) / 2f + 0.08f, _ => Height(q.X, q.Y) - 0.03f }, q.Y); }
        for (int k = 0; k < edge; k++) for (int j = 0; j + 1 < offs.Length; j++) { Model.Corner C(int a, int b) { Vector3 p = Bank(a, b), across = Bank(a + 1, b) - Bank((a + edge - 1) % edge, b), over = Bank(a, Math.Min(offs.Length - 1, b + 1)) - Bank(a, Math.Max(0, b - 1)); var n = Vector3.Normalize(Vector3.Cross(over, across)); return new(p, n.Y < 0f ? -n : n, new Vector2(p.X, p.Z) / 2.6f); } m.Quad(C(k, j), C(k + 1, j), C(k + 1, j + 1), C(k, j + 1), Y); }
        On(Mat.Paint, Rgb(158, 180, 204, 0.5f)); for (int k = 0; k < 46; k++) { float a = MathF.Tau * R(k, 301), r = 0.86f * MathF.Sqrt(R(k, 302)), turn = MathF.Tau * R(k, 303), bend = 1.6f * (R(k, 304) - 0.5f), long_ = 1.5f + 5f * R(k, 305), wide = 0.012f + 0.016f * R(k, 306); var at = new Vector2(PondX + MathF.Cos(a) * PondRX * r, PondZ + MathF.Sin(a) * PondRZ * r); for (int i = 0; i < 9; i++) { var d = new Vector2(MathF.Cos(turn), MathF.Sin(turn)); turn += bend / 9f; var next = at + d * (long_ / 9f); var e = new Vector2(-d.Y, d.X); if (OnPond(next.X, next.Y) > 0.96f) break; float w0 = wide * MathF.Sin((i + 0.1f) / 9.2f * MathF.PI), w1 = wide * MathF.Sin((i + 1f) / 9.2f * MathF.PI); Vector3 V(Vector2 p) => new(p.X, y + 0.004f, p.Y); m.Flat(V(at - e * w0), V(at + e * w0), V(next + e * w1), V(next - e * w1), Y); at = next; } }
        // Lines somebody has painted on it, a goal at each end, what the last ones have left
        Vector4 red = Rgb(178, 30, 40, 1.4f), blue = Rgb(20, 84, 156, 1.4f); void Line(float z, float wide, Vector4 c) { On(Mat.Paint, c); float reach = PondRX * MathF.Sqrt(MathF.Max(0f, 1f - MathF.Pow((z - PondZ) / PondRZ, 2f))) - 0.9f; m.Flat(new(PondX - reach, y + 0.005f, z - wide / 2f), new(PondX + reach, y + 0.005f, z - wide / 2f), new(PondX + reach, y + 0.005f, z + wide / 2f), new(PondX - reach, y + 0.005f, z + wide / 2f), Y); }
        Line(PondZ, 0.3f, red); foreach (int s in Two) { Line(PondZ + s * 4.6f, 0.3f, blue); Line(PondZ + s * 11.6f, 0.06f, red); } On(Mat.Paint, blue); m.Lathe(new(PondX, y + 0.006f, PondZ), Y, [new(2.3f, 0f), new(2.22f, 0.0004f)], 40); m.Lathe(new(PondX, y + 0.007f, PondZ), Y, [new(0.16f, 0f), new(0f, 0.0004f)], 14);
        foreach (int s in Two) In(Stand(new(PondX, y, PondZ + s * 11.6f), Z * s), Goal);
        foreach (var (dx, dz, turn) in new[] { (1.4f, 2.2f, 30f), (-2.6f, -5.1f, 110f) }) { On(Mat.Rubber, Black); m.Lathe(new(PondX + dx, y, PondZ + dz), Y, [new(0.076f, 0f), new(0.076f, 0.0254f), new(0f, 0.0254f)], 18); In(Turn(turn) * Move(PondX + dx + 0.5f, y + 0.01f, PondZ + dz + 0.2f), HockeyStick); } for (int k = 0; k < 4; k++) { var bank = At(PondX + PondRX + 1.9f, PondZ - 1.6f + 0.42f * k, 0f); In(Tip(72f - 9f * R(k, 136)) * Turn(26f * R(k, 137) + 66f) * Move(bank.X, bank.Y + 1.08f, bank.Z), HockeyStick); }
        foreach (int a in Two) foreach (int b in Two) Mast(At(PondX + a * 15.2f, PondZ + b * 18.5f, -0.3f), new(PondX + a * 2f, 0f, PondZ + b * 5f), a * 3 + b);
        // Strings of lamps from pole to pole around it
        var poles = Enumerable.Range(0, 10).Select(k => { float a = MathF.Tau * (k + 0.5f) / 10f; return At(PondX + MathF.Cos(a) * (PondRX + 2.6f), PondZ + MathF.Sin(a) * (PondRZ + 2.6f), -0.3f); }).ToArray(); m.Split = 0f;
        for (int k = 0; k < 10; k++)
        {
            On(Mat.Wood, Rgb(110, 88, 66, 0.6f)); m.Lathe(poles[k], Y, [new(0.075f, 0f), new(0.055f, 4.3f), new(0f, 4.32f)], 8); Lump(poles[k] + Y * 4.31f, 0.07f, 0.07f, 0.07f); Vector3 a = poles[k] + Y * 4.2f, b = poles[(k + 1) % 10] + Y * 4.2f; Vector3 At1(float t) => Vector3.Lerp(a, b, t) - Y * (4f * 0.75f * t * (1f - t)); On(Mat.Paint, Black); m.Tube(Enumerable.Range(0, 13).Select(i => At1(i / 12f)).ToArray(), 0.008f, 4);
            for (int i = 0; i < 9; i++) { var p = At1((i + 0.5f) / 9f) - Y * 0.06f; m.Shining(Lit, 1.9f); m.Ball(p - Y * 0.03f, 0.045f, 7, 5); m.Halo(p, 0.55f, Warm, 0.42f); } foreach (float t in new[] { 0.2f, 0.5f, 0.8f }) lamps.Add(Lamp.Bulb(zone, At1(t) - Y * 0.12f, 0.06f, L(Warm, 300f)));
        }
        // A hut to put skates on, a bench, a barrel, brooms and a shovel against the wall, somebody's snowman
        var hut = At(PondX - 4f, PondZ + PondRZ + 8.5f, 0f); House(hut, MathF.PI * 0.94f, 4.4f, 4.0f, 2.35f, Rgb(128, 42, 36, 0.5f), 301);
        foreach (float z in new[] { -6.5f, 3.5f }) { var b = At(PondX + PondRX + 2.4f, PondZ + z, 0.0f); On(Mat.Wood, Rgb(150, 112, 74, 0.7f)); m.Split = 0f; for (int k = 0; k < 3; k++) m.Box(b + new Vector3(-0.22f + k * 0.15f, 0.42f, -0.85f), b + new Vector3(-0.09f + k * 0.15f, 0.47f, 0.85f), 0.01f); foreach (float o in new[] { -0.65f, 0.65f }) m.Box(b + new Vector3(-0.2f, -0.3f, o - 0.05f), b + new Vector3(0.2f, 0.42f, o + 0.05f), 0.01f); Lump(b + new Vector3(0f, 0.47f, 0f), 0.24f, 0.86f, 0.12f); }
        var man = At(PondX + PondRX + 5.2f, PondZ - 11f, 0f); On(Mat.Snow, Snowy); m.Split = 0f; m.Ball(man + Y * 0.42f, 0.56f, 18, 12); m.Ball(man + Y * 1.16f, 0.4f, 18, 12); m.Ball(man + Y * 1.7f, 0.27f, 16, 10); On(Mat.Paint, Orange); m.Lathe(man + new Vector3(0.25f, 1.7f, 0f), new Vector3(1f, -0.05f, 0f), [new(0.035f, 0f), new(0f, 0.24f)], 8); On(Mat.Paint, Black); foreach (float z in new[] { -0.09f, 0.09f }) m.Ball(man + new Vector3(0.235f, 1.79f, z), 0.028f, 7, 5); for (int k = 0; k < 3; k++) m.Ball(man + new Vector3(0.36f + 0.02f * MathF.Sin(k * 1.6f), 1.36f - k * 0.17f, 0f), 0.03f, 7, 5); On(Mat.Paint, Crimson); m.Lathe(man + Y * 1.47f, Y, [new(0.27f, 0f), new(0.3f, 0.04f), new(0.26f, 0.09f), new(0.2f, 0.09f)], 14); m.Oriented(man + new Vector3(0.24f, 1.26f, 0.13f), Z, Y, X, new(0.06f, 0.24f, 0.02f), 0.01f); On(Mat.Paint, Royal); m.Lathe(man + Y * 1.9f, Y, [new(0.24f, 0f), new(0.25f, 0.05f), new(0.22f, 0.15f), new(0.1f, 0.25f), new(0f, 0.27f)], 12); On(Mat.Paint, White); m.Ball(man + Y * 2.2f, 0.065f, 8, 6); On(Mat.Wood, Bark); m.Rod(man + new Vector3(0f, 1.25f, 0.35f), man + new Vector3(0.1f, 1.62f, 1.0f), 0.018f, 5, true); m.Rod(man + new Vector3(0f, 1.25f, -0.35f), man + new Vector3(0.16f, 1.05f, -0.95f), 0.018f, 5, true); m.Split = Split;
    }

    /// <summary>A small goal of red pipe with a net of cord.</summary>
    void Goal()
    {
        const float w = 0.92f, h = 1.22f; On(Mat.Paint, Rgb(196, 28, 34, 1.4f)); m.Split = 0f; Pipe(0.03f, 8, false, V(-w, 0f, 0f), V(-w, h, 0f), V(w, h, 0f), V(w, 0f, 0f)); Pipe(0.022f, 7, false, V(-w, 0.021f, 0f), V(-w * 0.8f, 0.021f, 0.85f), V(w * 0.8f, 0.021f, 0.85f), V(w, 0.021f, 0f)); foreach (int s in Two) Pipe(0.018f, 7, false, V(s * w, h, 0f), V(s * w * 0.9f, h - 0.04f, 0.35f), V(s * w * 0.8f, 0.021f, 0.85f));
        On(Mat.Paint, White); Vector3 Back(float u, float v) => v < 0.3f ? V((2f * u - 1f) * w * (1f - 0.1f * v / 0.3f), h - 0.04f * v / 0.3f, 0.35f * v / 0.3f) : V((2f * u - 1f) * w * (0.9f - 0.1f * (v - 0.3f) / 0.7f), h - 0.04f - (h - 0.07f) * (v - 0.3f) / 0.7f, 0.35f + 0.5f * (v - 0.3f) / 0.7f); for (int k = 1; k < 16; k++) { float u = k / 16f; Bar(Back(u, 0f), Back(u, 0.3f), 0.004f, 3, false); Bar(Back(u, 0.3f), Back(u, 1f), 0.004f, 3, false); } for (int k = 1; k < 13; k++) { float v = k / 13f; Bar(Back(0f, v), Back(1f, v), 0.004f, 3, false); } foreach (int s in Two) for (int k = 1; k < 9; k++) { float y = h * k / 9f; Bar(V(s * w, y, 0f), V(s * (w * 0.8f + 0.06f * y), y, 0.85f - 0.5f * MathF.Pow(y / h, 1.6f)), 0.004f, 3, false); }
        Lump(P(0f, h + 0.02f, 0.05f), MathF.Abs(D(X).X) > 0.5f ? w * 0.8f : 0.04f, MathF.Abs(D(X).X) > 0.5f ? 0.04f : w * 0.8f, 0.07f); m.Split = Split;
    }

    /// <summary>Lying on its side, its blade at 0.</summary>
    void HockeyStick() { m.Split = 0f; On(Mat.Paint, Rgb(30, 32, 38, 1.2f)); Strip(V(0f, 0f, 0f), V(0.36f, 0.02f, 1.32f), 0.03f, 0.02f, 0.003f); On(Mat.Paint, Rgb(196, 150, 96)); Strip(V(0f, 0f, 0f), V(-0.27f, 0f, -0.05f), 0.07f, 0.012f, 0.003f); On(Mat.Cloth, White); Strip(V(0.3f, 0.017f, 1.1f), V(0.361f, 0.021f, 1.325f), 0.034f, 0.024f, 0.003f); m.Split = Split; }

    /// <summary>A tall mast with four strong lamps that look at the ice.</summary>
    void Mast(Vector3 foot, Vector3 target, int seed)
    {
        const float high = 14.2f; m.Split = 0f; On(Mat.Concrete, Rgb(150, 152, 156)); m.Lathe(foot, Y, [new(0.42f, 0f), new(0.42f, 0.75f), new(0f, 0.76f)], 12); On(Mat.Steel, Rgb(120, 125, 132, 0.8f)); m.Lathe(foot, Y, [new(0.17f, 0.6f), new(0.09f, high), new(0f, high + 0.02f)], 10); for (int k = 0; k < 30; k++) m.Beam(foot + new Vector3(0.05f, 2.6f + k * 0.38f, 0f), foot + new Vector3(0.36f, 2.6f + k * 0.38f, 0f), 0.02f, 0.02f, 0f, false);
        var way = Vector3.Normalize(new Vector3(target.X - foot.X, 0f, target.Z - foot.Z)); var side = Vector3.Cross(Y, way); foreach (float y in new[] { high - 1.0f, high - 0.1f }) m.Beam(foot + Y * y - side * 1.5f, foot + Y * y + side * 1.5f, 0.09f, 0.09f); var cold = Rgb(226, 238, 255);
        for (int k = 0; k < 4; k++)
        {
            var at = foot + Y * (k < 2 ? high - 1.0f : high - 0.1f) + side * ((k % 2 == 0 ? -1f : 1f) * 1.05f) + way * 0.28f; var d = Vector3.Normalize(target + side * ((k % 2 == 0 ? -3f : 3f)) - at); On(Mat.Paint, Rgb(66, 70, 76)); m.Lathe(at - d * 0.22f, d, [new(0f, 0f), new(0.16f, 0.02f), new(0.3f, 0.26f), new(0.34f, 0.3f), new(0.34f, 0.36f), new(0.29f, 0.36f)], 16); m.Shining(cold, 2.2f); m.Lathe(at + d * 0.1f, d, [new(0.3f, 0f), new(0f, 0.03f)], 16); m.Halo(at + d * 0.2f, 2.5f, cold, 0.42f); Lump(at + Y * 0.27f, 0.2f, 0.2f, 0.13f);
        }
        var head = foot + Y * (high - 0.55f) + way * 0.5f; lamps.Add(Lamp.Spot(zone, head, Vector3.Normalize(target - head), 30f, 62f, L(cold, 760f), 0.5f)); _ = seed; m.Split = Split;
    }

    void Woods()
    {
        // Real ones near the windows, simpler ones behind them, and the far edge of the wood as pictures
        var taken = new List<Vector2>(); int number = 0; bool Free(float x, float z, float room) { foreach (var t in taken) if ((t - new Vector2(x, z)).LengthSquared() < room * room) return false; taken.Add(new(x, z)); return true; }
        for (int k = 0; k < 900 && number < 58; k++)
        {
            float x = -WX - 4.5f - 44f * R(k, 140), z = -78f + 156f * R(k, 141), p = OnPond(x, z); if (p < 1.5f || new[] { -18.5f, 18.5f }.Any(b => new[] { -15.2f, 15.2f }.Any(a => MathF.Abs(x - PondX - a) < 3.4f && MathF.Abs(z - PondZ - b) < 3.4f)) || MathF.Abs(x - PondX + 4f) < 6f && MathF.Abs(z - PondZ - PondRZ - 8.5f) < 6.5f) continue; float far = -WX - x; if (R(k, 142) > (far < 15f ? 0.22f : 0.75f) || !Free(x, z, far < 15f ? 6f : 3.6f)) continue;
            float tall = 6.5f + 9.5f * R(k, 143) + (far > 25f ? 3f : 0f); if (far < 9f) tall = 8.5f + 5f * R(k, 144); Spruce(At(x, z, -0.25f), tall, far < 26f, k); number++;
        }
        for (int k = 0; k < 700; k++) { float x = -WX - 42f - 120f * R(k, 150), z = -230f + 460f * R(k, 151); if (!Free(x, z, 3.2f)) continue; float tall = 11f + 9f * R(k, 152); Card((R(k, 153) < 0.13f ? "birch" : "spruce " + k % 3), At(x, z, -0.4f), tall * 0.5f, tall, -WX - x < 75f ? 2 : 1, k); }
        // The hills are wooded, on this side and behind the town
        for (int k = 0; k < 900; k++) { float a = MathF.Tau * R(k, 160), r = 170f + 165f * MathF.Sqrt(R(k, 161)), x = MathF.Cos(a) * r, z = MathF.Sin(a) * r; if (Noise(x / 60f + 9f, z / 60f + 3f, 45) < 0.46f) continue; float tall = 13f + 9f * R(k, 162); Card("spruce " + k % 3, At(x, z, -0.5f), tall * 0.5f, tall, 1, k); }
        // A few at the ends of the hall, for whoever flies there
        for (int k = 0; k < 60; k++) { float x = -60f + 120f * R(k, 170), z = (R(k, 171) < 0.5f ? -1f : 1f) * (WZ + 9f + 60f * R(k, 172)); if (MathF.Abs(x) < 13f || MathF.Abs(x - 21f) < 10f && MathF.Abs(z) < WZ + 12f || x > ParkFrom - 4f || !Free(x, z, 4f)) continue; if (k < 14) Spruce(At(x, z, -0.25f), 7f + 7f * R(k, 173), false, 700 + k); else Card("spruce " + k % 3, At(x, z, -0.4f), 6f + 2f * R(k, 173), 12f + 4f * R(k, 173), 2, k); }
    }

    /// <summary>A whole tree as crossed pictures of one. "cards": 1 looks at the hall.</summary>
    void Card(string name, Vector3 foot, float wide, float tall, int cards, int seed)
    {
        var uv = art.Leaf(name); m.Split = 0f; float turn = cards == 1 ? MathF.Atan2(-foot.X, foot.Z) + 0.3f * (R(seed, 180) - 0.5f) : R(seed, 181) * MathF.PI, dark = 0.8f + 0.35f * R(seed, 182); if (R(seed, 183) < 0.5f) (uv.X, uv.Z) = (uv.Z, uv.X); On(Mat.Leaf, new(dark, dark, dark, 1f));
        for (int k = 0; k < cards; k++) { float a = turn + k * MathF.PI / cards; var right = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)); Model.Corner C(float u, float v) => new(foot + right * ((u - 0.5f) * wide) + Y * (v * tall), Vector3.Normalize(right * ((u - 0.5f) * 1.1f) + Y * 0.75f - Vector3.Normalize(new Vector3(foot.X, 0f, foot.Z)) * 0.35f), new(uv.X + (uv.Z - uv.X) * u, uv.Y + (uv.W - uv.Y) * v)); m.Quad(C(0f, 0f), C(1f, 0f), C(1f, 0.5f), C(0f, 0.5f), -foot); m.Quad(C(0f, 0.5f), C(1f, 0.5f), C(1f, 1f), C(0f, 1f), -foot); }
        m.Split = Split;
    }

    /// <summary>A spruce: its trunk, and branch over branch around it, each bent down by its snow.</summary>
    void Spruce(Vector3 foot, float tall, bool near, int seed)
    {
        m.Split = 0f; On(Mat.Wood, Bark); m.Lathe(foot, Y, [new(tall * 0.0135f + 0.03f, 0f), new(tall * 0.009f + 0.01f, tall * 0.4f), new(0.012f, tall * 0.97f), new(0f, tall)], near ? 8 : 5); int whorls = (int)(tall * (near ? 3.3f : 3.0f)), each = near ? 7 : 6; float reach = tall * (0.195f + 0.05f * R(seed, 190)), bare = 0.6f + 0.5f * R(seed, 191);
        for (int k = 0; k < whorls; k++)
        {
            float t = 1f - MathF.Pow(1f - (k + 0.35f) / whorls, 1.32f), y = bare + (tall - bare) * t, l0 = reach * (0.045f + 0.955f * MathF.Pow(1f - t, 0.88f));
            for (int j = 0; j < each; j++)
            {
                int s = seed * 1000 + k * 10 + j; float a = MathF.Tau * (j + 0.75f * R(s, 1) + 0.37f * k) / each, l = l0 * (0.82f + 0.36f * R(s, 2)), sag = (0.16f + 0.20f * (1f - t)) * (0.7f + 0.6f * R(s, 3)), lift = 0.08f + 0.22f * t + 0.55f * MathF.Pow(t, 6f); int which = R(s, 4) < 0.25f ? 2 : R(s, 4) < 0.65f ? 1 : 0; var uv = art.Leaf("branch " + which); if (R(s, 5) < 0.5f) (uv.Y, uv.W) = (uv.W, uv.Y);
                var o = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)); var side = new Vector3(-o.Z, 0f, o.X); float roll = 0.5f * (R(s, 6) - 0.5f), wide = l * 0.44f * (l < 0.8f ? 1.5f : 1.1f), k0 = 0.55f + 0.5f * R(s, 7); Vector3 P(float u) => foot + Y * (y + l * (lift * u - (sag + lift) * u * u)) + o * (l * u); var across = side + Y * roll; int bits = near ? 3 : 2;
                // Darker near the trunk, where little light gets
                Model.Corner C(float u, float v) { var p = P(u) + across * ((v - 0.5f) * wide) - Y * (MathF.Abs(v - 0.5f) * wide * 0.46f); return new(p, Vector3.Normalize(o * (0.35f + 0.5f * u) + Y * 0.9f + side * ((v - 0.5f) * 0.6f)), new(uv.X + (uv.Z - uv.X) * u, uv.Y + (uv.W - uv.Y) * v)); }
                On(Mat.Leaf); for (int b = 0; b < bits; b++) { float u0 = b / (float)bits, u1 = (b + 1f) / bits; Shaded(C(u0, 0f), C(u1, 0f), C(u1, 1f), C(u0, 1f), Y, c => { float r = new Vector2(c.P.X - foot.X, c.P.Z - foot.Z).Length() / MathF.Max(0.1f, l), d = k0 * (0.30f + 0.70f * MathF.Min(1f, r)); return new(d, d, d, 1f); }); }
            }
        }
        m.Split = Split;
    }

    // ---- snow in the air ----

    /// <summary>In front of both long sides. The tint says how bright each is: what falls past a window is lit from inside.</summary>
    void Falling()
    {
        var random = new Random(5); float D() => random.NextSingle();
        for (int k = 0; k < 15000; k++)
        {
            int s = k % 2 == 0 ? -1 : 1; float away = 0.5f + 34f * MathF.Pow(D(), 1.5f), z = -62f + 124f * D(), near = MathF.Exp(-away / 5f); bool window = Hall.Panes.Any(p => z > p.from - 1f && z < p.to + 1f); var c = Vector3.Lerp(new(0.40f, 0.47f, 0.62f), new(0.95f, 0.90f, 0.82f), near * (window ? 0.8f : 0.25f));
            m.Flake(new(s * (WX + away), D() * 15.4f, z), 0.010f + 0.018f * D() * D(), 0.75f + 0.55f * D(), D(), new(c, 1f));
        }
    }
}
