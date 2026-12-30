using System.Numerics;
using static Model;

/// <summary>The galleries on top of the end walls: railings with what people have painted for the match, banners, the school's band on one side and the last school play on the other.</summary>
sealed partial class Hall
{
    public const float Foot_ = Gallery + 0.2f, RailTop = Gallery + 1.2f;

    void Balcony(Wall w, int side)
    {
        float depth = HZ - (HL + 0.12f); string at = side > 0 ? "blue" : "red";
        // Its edge: a steel channel, painted
        Use(Mat.Paint, Team(side), null, 2.2f);
        On(w, -HX, Gallery, 0f, HX, Gallery + 0.2f, 0.14f, 0.01f, Side.All & ~(Side.Back | Side.Left | Side.Right));
        Use(Mat.Paint, Dark, null, 2.2f);
        On(w, -HX, Gallery - 0.05f, 0f, HX, Gallery, 0.08f, 0f, Side.Bottom | Side.Front);
        Tiled("gallery " + side, -HX, MathF.Min(w.O.Z, w.O.Z - w.N.Z * depth), HX, MathF.Max(w.O.Z, w.O.Z - w.N.Z * depth), Foot_, 12f, 0.94f);

        // Railing: the long rails, and stretches of posts and bars. From afar the bars are drawn
        Use(Mat.Paint, Gold, null, 2.2f); m.Rod(w.At(-HX, RailTop, 0f), w.At(HX, RailTop, 0f), 0.032f, 12);
        Use(Mat.Paint, Steel, null, 2.2f); foreach (float u in new[] { 0.1f, 0.94f }) m.Rod(w.At(-HX, Foot_ + u, 0f), w.At(HX, Foot_ + u, 0f), 0.014f, 8);
        const int posts = 32, stretches = 8; float gap = (2f * HX - 0.12f) / posts;
        for (int s = 0; s < stretches; s++)
        {
            int first = s * posts / stretches, last = (s + 1) * posts / stretches; float r0 = -HX + 0.06f + first * gap, r1 = -HX + 0.06f + last * gap, mid = (r0 + r1) / 2f; bool end = s == stretches - 1;
            In(Stand(w.At(mid, Foot_, 0f), -w.N), () => Group($"railing {at} {s + 1}", P(0f, 0.5f, 0f), () => Twice(() =>
            {
                for (int k = first; k < last + (end ? 1 : 0); k++)
                {
                    float x = -HX + 0.06f + k * gap - mid; On(Mat.Paint, Steel); Block(x - 0.025f, 0.01f, -0.025f, x + 0.025f, 0.97f, 0.025f, 0.004f); Block(x - 0.07f, 0f, -0.07f, x + 0.07f, 0.012f, 0.07f, 0.003f, Side.All & ~Side.Bottom); Fine(() => { On(Mat.Steel, Plated); foreach (int a in Two) foreach (int b in Two) Turned(x + a * 0.052f, 0.012f, b * 0.052f, 6, V(0.0095f, 0f), V(0.0095f, 0f), V(0.0095f, 0.007f), V(0f, 0.0075f)); });
                }
                float a0 = r0 - mid, a1 = r1 - mid; if (Rough) { On(Mat.Bars, Steel); Corner C(float x, float y) => new(P(x, y, 0f), D(-Z), new Vector2(x + mid, y)); m.Quad(C(a0, 0.1f), C(a1, 0.1f), C(a1, 0.94f), C(a0, 0.94f), D(-Z)); return; }
                On(Mat.Paint, Steel); for (int k = (int)MathF.Ceiling(r0 / 0.142f); k * 0.142f < r1; k++) { float x = k * 0.142f - mid; Bar(V(x, 0.1f, 0f), V(x, 0.94f, 0f), 0.0075f, 6, false); }
            })));
        }
        // Paper that people painted for the match, taped to the railing
        if (side > 0) { Paper(w, "paper1", -8.3f, 4.42f, 3.4f, 0.012f); Paper(w, "paper4", 9.6f, 4.42f, 3.4f, -0.014f); }
        else { Paper(w, "paper2", 6.9f, 4.42f, 3.4f, -0.02f); Paper(w, "paper3", -13.4f, 4.42f, 3.4f, 0.01f); }

        // The wall behind it: painted dark to shoulder height, two lines, cream above
        var back = new Wall(new Vector3(0f, 0f, side * HZ), w.R, w.N);
        var chart = m.NewChart("upper end wall " + side, back.At(-HX, Gallery, 0f), back.R * 2f * HX, new Vector3(0f, Roof - Gallery, 0f), back.N, 9f);
        void Band(Vector4 color, float u0, float u1) { Use(Mat.Block, color, chart); Panel(back, -HX, u0, HX, u1); }
        Band(Slate, Gallery, 5.4f); Band(Team(side), 5.4f, 5.8f); Band(WallCream, 5.8f, 6f); Band(Gold, 6f, 6.2f); Band(WallCream, 6.2f, Roof);
        if (side > 0)
        {
            float wide = 25f, high = wide / art.SignAspect("five");
            Use(Mat.Lettering, Blue with { W = 0.42f }, chart);
            m.Picture(back.At(-wide / 2f, 9.75f - high / 2f, 0.004f), back.R * wide, new Vector3(0f, high, 0f), art.Sign("five"));
            Hang(back, "banner6", -15.3f, 8.9f); Hang(back, "banner1", 15.3f, 8.9f);
        }
        else
        {
            foreach (var (name, r) in new[] { ("banner1", -13.1f), ("banner2", -10.4f), ("banner3", -7.7f), ("banner4", 6.1f), ("banner5", 8.8f), ("banner6", 11.5f) }) Hang(back, name, r, 9.75f);
        }
        Use(Mat.Rubber, Rgb(34, 36, 40), null, 0f); On(back, -HX, Foot_, 0f, HX, Foot_ + 0.1f, 0.012f, 0.004f);
        // Up there one comes by stairs outside
        In(Stand(back.At(side * 24.5f, Foot_, 0f), -back.N), () => Group("gallery door " + at, P(0f, 1.3f, 0f), () => Twice(() => { ExitDoor(false, Roof - Foot_); In(Move(-1.0f, 0f, 0f), Extinguisher); In(Move(0.86f, 1.55f, 0f), () => Plate3("stairs", 0.24f)); In(Move(-0.98f, 1.86f, 0f), () => Plate3("plan", 0.36f)); In(Move(-1.75f, 0f, 0f), () => Radiator(1f)); })));
        foreach (float r in new[] { side < 0 ? -28.2f : -27.5f, -3.4f, 27.9f }) { string n = $"gallery radiator {at} {(int)r}"; In(Stand(back.At(r, Foot_, 0f), -back.N), () => Group(n, P(0f, 0.4f, 0f), () => Twice(() => Radiator(1.8f)))); }
        if (side > 0) Band_(); else Play();
        Supporters(side); FarEnds(side);
    }

    /// <summary>Something up there, by its place in the hall.</summary>
    void Up(string name, float x, float z, Vector3 away, float turn, float middle, Action what) => In(Turn(turn) * Stand(V(x, Foot_, z), away), () => Group(name, P(0f, middle, 0f), () => Twice(what)));

    void Paper(Wall w, string name, float r, float u, float width, float turn)
    {
        var uv = art.Print(name); float height = width / art.PrintAspect(name); In(Stand(w.At(r, u, 0f), -w.N), () => Group(name, P(0f, 0f, 0f), () => Twice(() => In(Roll(turn * 180f / MathF.PI), () =>
        {
            // Held at the top, loose below, creased where it was folded
            int nx = Rough ? 12 : 44, ny = Rough ? 3 : 12; Vector3 At(float s, float t) { float loose = 1f - t, n = 0.043f + loose * (0.035f + 0.02f * MathF.Sin(s * 9f + r)) + 0.01f * MathF.Sin(s * 23f) + loose * loose * 0.012f * MathF.Sin(s * 41f + t * 7f), crease = 0.006f * MathF.Max(0f, 1f - MathF.Abs(MathF.IEEERemainder(s * 4f, 1f)) * 18f); return V((s - 0.5f) * width, (t - 0.5f) * height - (t > 0.9f ? 0.02f * MathF.Pow(MathF.Sin(s * MathF.PI * 4f), 2f) * (t - 0.9f) * 10f : 0f), -n - crease); }
            foreach (int face in Two) { if (face > 0) On(Mat.Print, Vector4.One); else On(Mat.Paint, Rgb(222, 216, 200, 0.4f)); Corner C(int i, int j) { float s = i / (float)nx, t = j / (float)ny; Vector3 ds = At(MathF.Min(1f, s + 0.01f), t) - At(MathF.Max(0f, s - 0.01f), t), dt = At(s, MathF.Min(1f, t + 0.02f)) - At(s, MathF.Max(0f, t - 0.02f)); var q = At(s, t); q.Z += face > 0 ? 0f : 0.0012f; return new(P(q), D(Vector3.Normalize(Vector3.Cross(dt, ds))) * face, face > 0 ? new(uv.X + (uv.Z - uv.X) * s, uv.Y + (uv.W - uv.Y) * t) : new Vector2(s * 3f, t)); } for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) m.Quad(C(i, j), C(i + 1, j), C(i + 1, j + 1), C(i, j + 1), D(-Z) * face); }
            foreach (float s in new[] { -0.48f, -0.16f, 0.17f, 0.48f }) In(Roll(80f + s * 23f) * Move(s * width, height / 2f - 0.02f, At(s + 0.5f, 1f - 0.02f / height).Z - 0.0016f), () => Big("tape", 0f, 0f, 0f, 0.14f));
        }))));
    }

    /// <summary>A felt banner on a pole, two cords and a hook.</summary>
    void Hang(Wall w, string name, float r, float top) => In(Stand(w.At(r, top, 0f), -w.N), () => Group($"{name} {(w.O.Z > 0f ? "blue" : "red")}", P(0f, -1.3f, 0f), () => Twice(() =>
    {
        const float half = 0.86f, high = half * 2f * 416f / 240f, shoulder = 1f - 349f / 416f - 0.02f; var uv = art.Print(name); float phase = r * 1.7f; On(Mat.Felt, Vector4.One); m.Split = 0f;
        Vector3 At(float s, float t) => V((s - 0.5f) * 2f * half, -(1f - t) * high, -0.07f - (1f - t) * 0.02f - 0.016f * (1f - t * 0.7f) * MathF.Sin(s * 11f + phase) - 0.006f * MathF.Sin(s * 27f + phase + t * 3f)); int nx = Rough ? 12 : 36, ny = Rough ? 4 : 14; float Bottom(float s) => shoulder * MathF.Abs(s - 0.5f) * 2f;
        Corner C(int i, int j) { float s = i / (float)nx, t = Bottom(s) + (1f - Bottom(s)) * j / ny; Vector3 ds = At(s + 0.01f, t) - At(s - 0.01f, t), dt = At(s, t + 0.01f) - At(s, t - 0.01f); return new(P(At(s, t)), D(Vector3.Normalize(Vector3.Cross(dt, ds))), new(uv.X + (uv.Z - uv.X) * s, uv.Y + (uv.W - uv.Y) * t)); }
        for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) m.Quad(C(i, j), C(i + 1, j), C(i + 1, j + 1), C(i, j + 1), D(-Z));
        On(Mat.Wood, Dim(Beech, 0.7f)); Turned(V(-half - 0.09f, 0f, -0.075f), X, 14, V(0f, 0f), V(0.018f, 0.004f), V(0.026f, 0.02f), V(0.016f, 0.04f), V(0.017f, 0.05f), V(0.017f, 2f * half + 0.13f), V(0.016f, 2f * half + 0.14f), V(0.026f, 2f * half + 0.16f), V(0.018f, 2f * half + 0.176f), V(0f, 2f * half + 0.18f));
        On(Mat.Cloth, Gold); foreach (int s in Two) Pipe(0.005f, 6, false, V(s * half, 0.01f, -0.075f), V(0f, 0.42f, -0.03f)); On(Mat.Steel, Plated); Panel(0f, 0.42f, 0.03f, 0.05f, 0.004f, -0.006f, -0.001f, 0.001f); Pipe(0.005f, 8, false, V(0f, 0.41f, -0.004f), V(0f, 0.405f, -0.035f), V(0f, 0.43f, -0.045f));
        // A fringe along the bottom, tassels on the cords
        Fine(() => { On(Mat.Cloth, Gold); for (int k = 0; k <= 70; k++) { float s = (k + 0.5f) / 71f; var p = At(s, Bottom(s)); Bar(p, p + V(0.002f * MathF.Sin(k * 2.1f), -0.05f, -0.002f), 0.0032f, 4, false); } foreach (int s in Two) Turned(V(s * (half + 0.03f), -0.03f, -0.075f), -Y, 10, V(0f, 0f), V(0.012f, 0.012f), V(0.009f, 0.024f), V(0.016f, 0.05f), V(0.02f, 0.13f), V(0f, 0.132f)); });
    })));

    // ---- the band ----

    void Band_()
    {
        Up("drums", 4.6f, 50.2f, Z, -6f, 0.6f, DrumKit);
        Up("band left", 1.4f, 48.8f, Z, 10f, 0.7f, () => { In(Turn(180f) * Move(0f, 0f, -0.55f), () => MusicStand(4f)); In(Move(-0.95f, 0f, 0.0f), () => { In(Turn(180f) * Move(0f, 0f, -0.55f), () => MusicStand(-6f)); FoldingChair(SchoolBlue); In(Tip(90f) * Roll(4.7f) * Turn(43f) * Move(-0.046f, 0.4812f, -0.025f), Trumpet); }); FoldingChair(SchoolBlue); });
        Up("band right", 7.9f, 48.9f, Z, -12f, 0.7f, () => { FoldingChair(SchoolBlue); In(Turn(180f) * Move(0f, 0f, -0.55f), () => MusicStand(0f)); In(Move(1.0f, 0f, 0.12f), () => { FoldingChair(SchoolBlue); ChairJacket(Rgb(150, 34, 38)); }); In(Turn(20f) * Move(1.75f, 0f, -0.1f), Tuba); In(Turn(-14f) * Move(-0.75f, 0f, 0.1f), () => FlightCase(0.62f, 0.36f, 0.4f, Rgb(40, 36, 34), 11, "band", false)); });
        Up("band speaker", 3.3f, 47.0f, -Z, 0f, 1.2f, () => { Loudspeaker(8f); }); Up("mascot", -3.6f, 48.5f, Z, 9f, 0.5f, Mascot); Up("boombox", 10.9f, 47.4f, Z, 6f, 0.3f, () => { FlightCase(0.7f, 0.42f, 0.5f, Rgb(28, 60, 130), 12, "cables"); In(Turn(-6f) * Move(0f, 0.562f, 0f), Boombox); });
        Up("camera 2", -2.15f, 46.75f, -Z, 0f, 1.2f, () => { Tripod(1.3f); In(Move(0f, 1.5f, 0f), () => { FluidHead(); In(Tip(11f), () => Tilted(2)); }); });
        Up("camera 2 things", -3.3f, 46.75f, -Z, 0f, 0.4f, () => { FlightCase(0.62f, 0.5f, 0.5f, Rgb(36, 40, 48), 14, "camera"); Put_(-0.06f, 0.642f, -0.05f, 12f, () => Laptop("screen edit", Graphite, "sticky b", 22f)); Fine(() => { Put_(0.24f, 0.642f, -0.12f, 10f, () => PaperCup(true)); Put_(0.22f, 0.642f, 0.14f, -30f, () => Phone("phone photo")); }); In(Turn(170f) * Move(-0.95f, 0f, -0.55f), () => FoldingChair(Rgb(40, 42, 48))); });
        Up("talk case", -6.5f, 47.7f, Z, -8f, 0.5f, () => { FlightCase(1.06f, 0.56f, 0.6f, Rgb(30, 46, 96), 18, "a-v club", true, true); Fine(() => { On(Mat.Rubber, Coal); Loops(0.84f, 0f, -0.1f, 0.2f, 0.0065f, 6, 9); }); });
        Up("lockers gallery", -20.1f, HZ, Z, 0f, 1f, () => { Lockers(12, 31, Rgb(60, 84, 128)); In(Move(-1.6f, 1.92f, -0.23f), () => CardBox(0.5f, 0.3f, 0.36f, "s c", 21)); In(Move(0.9f, 1.92f, -0.22f), () => Loose(Ball.Kind.Dodge, 0f, 0f, 0f, 81)); });
        Up("cola gallery", 20.4f, HZ - 0.05f, Z, 0f, 1f, () => { ColaMachine(); In(Move(-0.95f, 0f, -0.2f), () => Bin(true, 22)); });
        Up("chairs gallery", -13.2f, 51.7f, Z, 3f, 0.6f, () => { ChairTrolley(8); }); Up("mats gallery", 15.6f, 51.9f, Z, 0f, 0.5f, () => { for (int k = 0; k < 4; k++) { int n = k; In(Turn(6f * n) * Move(-0.7f + 0.46f * k, 0f, -0.05f * (k % 2)), () => MatRollUp(n % 3 == 0 ? Rgb(60, 140, 90) : MatBlue)); } });
        Up("photos gallery", 12.2f, HZ, Z, 0f, 1.6f, () => { In(Move(-0.5f, 1.65f, 0f), () => Photo("photo 2016", 0.62f, 11)); In(Move(0.45f, 1.62f, 0f), () => Photo("photo 2008", 0.62f, 12)); });
        Up("posters gallery", -8.6f, HZ, Z, 0f, 1.6f, () => { In(Move(-0.4f, 1.6f, 0f), () => Poster("dance")); In(Move(0.4f, 1.6f, 0f), () => Poster("play")); });
    }

    // ---- what is left of the school play ----

    void Play()
    {
        In(Stand(V(1.6f, Foot_, -47.55f), Z), Press); Up("lake", -4.4f, -51.2f, -Z, 0f, 1f, Lake); Up("moon", 0.4f, -52.1f, -Z, 0f, 1.5f, Moon);
        Up("stage lamps", 4.6f, -51.6f, -Z, -8f, 0.5f, () => { FlightCase(1.1f, 0.62f, 0.6f, Rgb(34, 36, 42), 15, "lights"); In(Turn(-4f) * Move(0.05f, 0.762f, 0.01f), () => FlightCase(0.8f, 0.36f, 0.5f, Rgb(120, 34, 36), 16, "cables", false)); In(Turn(7f) * Move(1.15f, 0f, 0.02f), () => FlightCase(0.8f, 0.7f, 0.6f, Rgb(30, 60, 130), 17, "balls")); });
        Up("costumes", 8.6f, -51.7f, -Z, 4f, 0.9f, Costumes); Up("boxes red", 11.4f, -51.9f, -Z, 0f, 0.5f, () => { CardBox(0.6f, 0.42f, 0.46f, "s fragile", 31); In(Turn(5f) * Move(0.03f, 0.42f, 0f), () => CardBox(0.5f, 0.32f, 0.4f, "s a", 32)); In(Turn(-9f) * Move(0.7f, 0f, 0.02f), () => CardBox(0.55f, 0.5f, 0.45f, "s b", 33)); In(Turn(20f) * Move(-0.86f, 0f, -0.05f), LostBox); });
        Up("lockers gallery red", 19.6f, -HZ, -Z, 0f, 1f, () => { Lockers(12, 37, Rgb(150, 52, 48)); In(Move(1.2f, 1.92f, -0.23f), () => Rucksack(Rgb(40, 110, 90), 5)); });
        Up("old box", -11.8f, -51.4f, -Z, 6f, 0.6f, () => VaultingBox(9)); Up("chairs gallery red", 14.6f, -51.6f, -Z, 0f, 0.6f, () => ChairTrolley(12)); Up("old mats", -14.6f, -51.5f, -Z, -3f, 0.4f, () => { MatPile(7, 12); });
        Up("snacks gallery", -19.6f, -HZ + 0.05f, -Z, 0f, 1f, () => { SnackMachine(8); In(Move(1.05f, 0f, -0.2f), () => Bin(false, 24)); }); Up("posters gallery red", -16.8f, -HZ, -Z, 0f, 1.6f, () => { In(Move(-0.4f, 1.6f, 0f), () => Poster("play")); In(Move(0.4f, 1.6f, 0f), () => Poster("five")); });
        Up("fan drum", -3.6f, -47.1f, -Z, 0f, 0.5f, () => { On(Mat.Paint, Rgb(170, 34, 34, 1.5f)); In(Move(0f, 0.12f, 0f), () => Drum(V(0f, 0f, 0f), Y, 0.36f, 0.46f, Rgb(176, 30, 34, 1.6f), 12)); On(Mat.Paint, Coal); for (int k = 0; k < 3; k++) { float a = k * MathF.Tau / 3f; Bar(V(0.3f * MathF.Cos(a), 0f, 0.3f * MathF.Sin(a)), V(0.325f * MathF.Cos(a), 0.2f, 0.325f * MathF.Sin(a)), 0.012f, 8); } Fine(() => { On(Mat.Wood, Maple); foreach (int s in Two) { In(Turn(20f + 30f * s) * Move(s * 0.05f, 0.592f, 0f), () => { Bar(V(-0.2f, 0f, 0f), V(0.16f, 0.012f, 0f), 0.009f, 8); On(Mat.Cloth, Snowy); m.Ball(P(0.18f, 0.028f, 0f), 0.028f, 12, 8); On(Mat.Wood, Maple); }); } }); });
    }

    /// <summary>The school paper has the best seats: a table at the railing for whoever writes and whoever takes the pictures.</summary>
    void Press()
    {
        const float hx = 0.95f, hz = 0.38f, h = 0.76f;
        Tops(hx, hz, h); Group("press table", P(0f, 0.6f, 0f), () =>
        {
            Twice(() => { Table(hx, hz, h, Rgb(120, 28, 34)); foreach (var (x, turn, color) in new[] { (-0.46f, 171f, Crimson), (0.52f, 190f, SchoolBlue) }) In(Turn(turn) * Move(x, 0f, -0.8f), () => { FoldingChair(Vary(color, (int)(x * 10f) + 60, 3, 0.05f)); if (x > 0f) ChairJacket(Rgb(70, 74, 60)); }); });
            Group("press things", P(0f, h, 0f), () => { var was = desk; desk = (here, h, hz); Twice(PressThings); desk = was; });
        });
    }

    void PressThings()
    {
        const float y = 0.76f; Put_(-0.5f, y, 0.03f, 7f, () => Laptop("screen story", Silver, "sticky a", 20f)); Put_(0.42f, y, 0.05f, -9f, () => Laptop("screen shots", Rgb(60, 64, 72), null, 24f)); Put_(0.02f, y, 0.1f, 14f, PhotoCamera);
        Fine(() =>
        {
            Put_(-0.02f, y, -0.23f, -6f, () => Papers("page", 5, 7)); Put_(0.13f, y, -0.18f, 52f, () => Pen(Royal)); Put_(-0.82f, y, -0.12f, 30f, () => Mug("mug rock", Navy)); Put_(0.76f, y, -0.2f, -12f, () => Phone("phone photo")); Put_(0.84f, y, 0.12f, 0f, () => PaperCup(true)); Put_(-0.8f, y, 0.16f, -24f, () => Tablet("tablet"));
            Put_(-0.14f, y, 0.31f, 0f, () => NamePlate("press")); Put_(0.74f, y, -0.02f, 0f, () => Mouse(Coal)); In(Turn(24f) * Move(1.12f, 0f, -0.42f), () => Rucksack(Rgb(52, 60, 76), 13)); In(Move(0.2f, 0f, 0.05f), () => PowerStrip(4));
        });
    }

    /// <summary>Scenery for Swan Lake: three rows of waves, two swans, reeds. Plywood, painted on one side, propped up behind.</summary>
    void Lake()
    {
        void Prop(float x, float z, float high) { On(Mat.Wood, Maple); Strip(V(x, high * 0.75f, z + 0.02f), V(x, 0.02f, z + 0.45f), 0.04f, 0.025f, 0.002f); Strip(V(x, 0.012f, z + 0.02f), V(x, 0.012f, z + 0.47f), 0.05f, 0.022f, 0.002f); }
        for (int row = 0; row < 3; row++)
        {
            float z = -0.75f + row * 0.55f, y = 0.34f + 0.11f * row, shift = row * 0.33f; int n = Rough ? 24 : 72; var line = new List<Vector2> { V(-2.3f, 0f), V(2.3f, 0f) }; for (int k = n; k >= 0; k--) { float t = k / (float)n, a = (t * 7f + shift) % 1f; line.Add(V(-2.3f + 4.6f * t, y + 0.13f * MathF.Pow(MathF.Abs(MathF.Sin(a * MathF.PI)), 0.7f))); }
            On(Mat.Paint, new[] { Rgb(46, 108, 190), Rgb(34, 84, 162), Rgb(24, 62, 130) }[row]); Upright(line.ToArray(), z - 0.009f, z + 0.009f, 0f); Prop(-1.6f, z + 0.01f, y); Prop(1.6f, z + 0.01f, y); float crest = y; int r = row; Fine(() => { On(Mat.Paint, Rgb(214, 232, 246)); for (int k = 0; k < 7; k++) { float c = -2.3f + 4.6f * (k + 0.5f - shift) / 7f; if (c < -2.05f || c > 2.05f) continue; Pipe(0.008f, 5, false, Enumerable.Range(0, 9).Select(i => { float u = i / 8f - 0.5f; return V(c + u * 0.4f, crest + 0.075f - 0.3f * u * u, z - 0.012f); }).ToArray()); } });
        }
        foreach (var (x, z, k, turn) in new[] { (-0.95f, -0.48f, 1f, 1f), (0.95f, 0.07f, 0.92f, -1f) }) In(Move(x, 0.3f, z), () =>
        {
            // What holds it up from behind: two battens, each on a foot
            On(Mat.Wood, Maple); foreach (float at in new[] { -0.28f, 0.16f }) { float b = at * k * turn; Block(b - 0.021f, -0.278f, 0.0095f, b + 0.021f, 0.3f * k, 0.0315f, 0.002f); Block(b - 0.021f, -0.3f, -0.2f, b + 0.021f, -0.278f, 0.24f, 0.002f); Strip(V(b, -0.285f, 0.2f), V(b, -0.02f, 0.036f), 0.03f, 0.018f, 0.002f); }
            // A body like a boat with a tail, a neck like a question mark
            Vector2 S(float a, float b) => V(a * k * turn, b * k); var body = Smooth(Rough ? 2 : 6, new[] { S(-0.62f, 0.12f), S(-0.5f, 0.02f), S(-0.1f, -0.04f), S(0.36f, 0.02f), S(0.52f, 0.2f), S(0.5f, 0.44f), S(0.42f, 0.36f), S(0.2f, 0.42f), S(-0.1f, 0.44f), S(-0.38f, 0.32f), S(-0.66f, 0.42f), S(-0.62f, 0.12f) }.Select(q => V(q.X, q.Y, 0f)).ToArray()).Select(q => V(q.X, q.Y)).ToArray(); var closed = body[..^1]; if (turn < 0f) closed = closed.Reverse().ToArray();
            On(Mat.Paint, Rgb(244, 244, 240)); Upright(closed, -0.009f, 0.009f, 0f); var neck = Smooth(Rough ? 3 : 7, V(0.42f * k * turn, 0.2f * k, 0f), V(0.52f * k * turn, 0.5f * k, 0f), V(0.36f * k * turn, 0.82f * k, 0f), V(0.42f * k * turn, 1.1f * k, 0f), V(0.6f * k * turn, 1.14f * k, 0f)); int n = neck.Length; var edge = new List<Vector2>(); for (int side = 0; side < 2; side++) for (int i = 0; i < n; i++) { int j = side == 0 ? i : n - 1 - i; var d = neck[Math.Min(n - 1, j + 1)] - neck[Math.Max(0, j - 1)]; d = Vector3.Normalize(d); float wide = (0.085f - 0.03f * j / n + (j > n - 5 ? 0.02f : 0f)) * k; var o = V(d.Y, -d.X, 0f) * (side == 0 ? wide : -wide); edge.Add(V(neck[j].X + o.X, neck[j].Y + o.Y)); } Upright(edge.ToArray(), -0.013f, 0.009f, 0f);
            On(Mat.Paint, Rgb(232, 116, 30)); var beak = new[] { S(0.63f, 1.19f), S(0.63f, 1.09f), S(0.82f, 1.06f) }; if (turn > 0f) beak = beak.Reverse().ToArray(); Upright(turn > 0f ? [S(0.63f, 1.09f), S(0.82f, 1.06f), S(0.63f, 1.19f)] : [S(0.63f, 1.19f), S(0.82f, 1.06f), S(0.63f, 1.09f)], -0.016f, 0.006f, 0f);
            Fine(() => { On(Mat.Paint, Coal); Turned(V(0.58f * k * turn, 1.155f * k, -0.0135f), -Z, 12, V(0.016f, 0f), V(0f, 0.001f)); On(Mat.Paint, Rgb(190, 200, 214)); foreach (float dy in new[] { 0f, 0.09f, 0.18f }) Pipe(0.007f, 5, false, Smooth(5, V((-0.34f + dy * 0.6f) * k * turn, (0.16f + dy) * k, -0.011f), V(-0.05f * k * turn, (0.1f + dy) * k, -0.011f), V((0.3f - dy * 0.5f) * k * turn, (0.17f + dy) * k, -0.011f))); });
        });
        // Reeds, tied up in a bundle and never put away
        Fine(() => { for (int k = 0; k < 16; k++) { float x = 1.95f + 0.22f * R(k, 1), z = -1.0f + 0.2f * R(k, 2), lean = 0.12f * (R(k, 3) - 0.5f), h = 1.1f + 0.4f * R(k, 4); On(Mat.Paint, Vary(Rgb(80, 130, 62), k, 5, 0.15f)); Bar(V(x, 0f, z), V(x + lean, h, z + lean), 0.006f, 5); if (k % 2 == 0) { On(Mat.Cloth, Rgb(104, 66, 38)); Bar(V(x + lean * 0.86f, h * 0.86f, z + lean * 0.86f), V(x + lean * 1.02f, h * 1.02f, z + lean * 1.02f), 0.017f, 8); } } });
    }

    /// <summary>The moon it was all played under, leaning at the wall.</summary>
    void Moon()
    {
        In(Tip(6f) * Move(0f, 1.32f, 0.1f), () =>
        {
            On(Mat.Paint, Rgb(248, 226, 140)); Turned(V(0f, 0f, 0.01f), -Z, 64, V(1.3f, 0f), V(1.3f, 0.02f), V(0f, 0.02f)); On(Mat.Paint, Rgb(226, 198, 108)); foreach (var (x, y, r) in new[] { (-0.5f, 0.42f, 0.24f), (0.38f, 0.62f, 0.14f), (0.62f, -0.12f, 0.2f), (-0.22f, -0.4f, 0.3f), (0.24f, -0.82f, 0.13f), (-0.86f, -0.24f, 0.11f), (0.08f, 0.16f, 0.09f) }) Turned(V(x, y, -0.0102f), -Z, 30, V(r, 0f), V(0f, 0.001f));
            Fine(() => { On(Mat.Steel, Plated); foreach (int s in Two) { Pipe(0.006f, 7, true, Enumerable.Range(0, 14).Select(k => V(s * 0.7f + 0.02f * MathF.Cos(k * MathF.Tau / 14f), 1.12f + 0.02f * MathF.Sin(k * MathF.Tau / 14f), -0.014f)).ToArray()); On(Mat.Cloth, Rgb(206, 196, 168)); Cable(0.004f, 5, V(s * 0.7f, 1.14f, -0.014f), V(s * 0.72f, 0.9f, -0.03f), V(s * 0.66f, 0.5f, -0.02f), V(s * 0.74f, 0.2f, -0.025f)); On(Mat.Steel, Plated); } });
        });
    }

    // ---- who comes to watch from up here ----

    /// <summary>Low benches along the railing, and what lies on them and under them.</summary>
    void Supporters(int side)
    {
        string at = side > 0 ? "blue" : "red"; var team = side > 0 ? Rgb(34, 72, 176) : Rgb(182, 34, 38); var away = Z * side;
        foreach (var (x, k) in side > 0 ? new[] { (-18.6f, 0), (-14.2f, 1), (-9.6f, 2), (14.8f, 3), (19.4f, 4), (25.1f, 5), (-23.6f, 6), (-27.75f, 7) } : new[] { (18.4f, 0), (13.6f, 1), (8.4f, 2), (-9.4f, 3), (-14f, 4), (-18.8f, 5), (23.6f, 6), (-25.2f, 7) })
        {
            int seed = k + (side > 0 ? 100 : 200); Up($"supporters {at} {k + 1}", x, side * 47.25f, -away, 1.5f * (R(seed, 1) - 0.5f), 0.4f, () =>
            {
                GymBench(3.6f); In(Move(0.15f, 0f, -1.05f), () => GymBench(3.6f)); Fine(() =>
                {
                    float y = 0.34f; for (int i = 0; i < 5; i++)
                    {
                        int n = seed * 7 + i; float px = -1.5f + 0.72f * i + 0.3f * R(n, 2), pz = i % 2 == 0 ? 0f : -1.05f, turn = 50f * (R(n, 3) - 0.5f);
                        // The end of a scarf hangs down beside the legs of the bench, not through them
                        if (n % 6 == 3) { turn = 0f; px = MathF.Min(px, 1.45f); foreach (float leg in new[] { -1.48f, 0f, 1.48f }) { float by = px - 0.2f - leg - (pz < 0f ? 0.15f : 0f); if (MathF.Abs(by) < 0.17f) px += (by < 0f ? -0.17f : 0.17f) - by; } }
                        In(Turn(turn) * Move(px, y, pz), () => { switch (n % 6) { case 0: Carton(true, n); break; case 1: In(Turn(-80f), () => FoamHandLying(team)); break; case 2: PaperCup(true); break; case 3: Scarf(team, n); break; case 4: Can("can b"); In(Move(0.12f, 0f, 0.03f), () => Programmes(1, n)); break; default: Rucksack(Vary(team, n, 4, 0.2f), n); break; } });
                    }
                    In(Turn(20f) * Move(-1.05f, 0f, 0.33f), () => SportsBag(Rgb(64, 68, 76), false, seed)); In(Move(0.9f, 0f, 0.36f), () => Crumpled(V(0f, 0.03f, 0f), 0.034f, seed, Snowy)); In(Turn(50f) * Move(0.3f, 0f, -0.5f), () => CartonLying(seed));
                });
            });
        }
        // Flags on poles, tied to the railing. Not in the middle: behind it, at x 0 and 7.5 m up, is the game's camera for whoever picks a position
        foreach (float x in side > 0 ? new[] { -11.9f, -6.4f, 13.0f, 23.4f } : new[] { 11.1f, 5.9f, -4.5f, -22.6f }) { string n = $"flag {at} {(int)x}"; In(Stand(V(x, Foot_, side * (HL + 0.12f)), away), () => Group(n, P(0f, 1.6f, 0f), () => Twice(() => Flag(team, (int)MathF.Abs(x))))); }
    }

    /// <summary>A scarf in the colours of a team, thrown over an edge.</summary>
    void Scarf(Vector4 team, int seed)
    {
        // It hangs down in front, comes over the edge, turns and lies along the bench: where it is, which way it is wide, which way is up on it
        const float hang = 0.27f, step = 0.0225f, wide = 0.125f; int n = Rough ? 12 : 36, each = Rough ? 1 : 3; float real = step * 36f / n; var at = new List<(Vector3 o, Vector3 across, Vector3 up)>(); var here_ = V(-0.2f, 0.007f, -0.1f); float turn = 0f;
        for (int k = 0; k <= n; k++)
        {
            float s = k * real; if (s < hang) { float f = 0.007f * MathF.Sin(s * 23f + seed); at.Add((V(-0.2f + 0.02f * (1f - s / hang), s - hang - 0.012f, -0.129f - f), X, -Z)); continue; } if (s < hang + real) { at.Add((V(-0.2f, 0.002f, -0.121f), X, Vector3.Normalize(Y - Z))); continue; }
            turn = MathF.Min(1.5f + 0.12f * MathF.Sin(seed), turn + real / 0.1f); here_ += V(MathF.Sin(turn), 0f, MathF.Cos(turn)) * real; at.Add((here_ + V(0f, 0.004f + 0.004f * MathF.Sin(s * 19f + seed), 0f), V(MathF.Cos(turn), 0f, -MathF.Sin(turn)), Y));
        }
        Vector2[] flat = [V(-0.5f, -0.5f), V(0.5f, -0.5f), V(0.5f, 0.5f), V(-0.5f, 0.5f)]; for (int k = 0; k < n; k += each) { int from = k; On(Mat.Cloth, k / each % 2 == 0 ? team : Snowy); Loft(flat, each, t => { var (o, across, up) = at[Math.Min(n, from + (int)MathF.Round(t * each))]; return (o, across * wide, up * 0.008f); }, k == 0 || k + each >= n); }
        Fine(() => { foreach (int e in new[] { 0, n }) { var (o, across, up) = at[e]; var on = Vector3.Normalize(o - at[e == 0 ? 1 : n - 1].o); On(Mat.Cloth, Snowy); for (int k = 0; k < 9; k++) { var p = o + across * (wide * ((k + 0.5f) / 9f - 0.5f)); Bar(p, p + on * 0.035f + across * (0.008f * (R(seed + k, 121) - 0.5f)) - (e == 0 ? Vector3.Zero : up * 0.004f), 0.0026f, 5); } } });
    }

    /// <summary>Cord around a pole and the rail it leans on, crossed over each other. The rail runs along x, r thick, z away from the pole's axis.</summary>
    void Lashing(float y, float z, float r)
    {
        const float cord = 0.0033f; for (int k = 0; k < 5; k++)
        {
            // Three loops one way, two over them the other way
            bool over = k % 2 == 1; float shift = over ? 0.008f * (k - 2) / 2f : 0.004f * (k - 2), wide = (0.029f + MathF.Abs(shift)) * (over ? -1f : 1f), front = 0.014f + cord + (over ? 0.006f : 0f), back = MathF.Abs(z) + r + cord + (over ? 0.006f : 0f), high = (r + cord) * 1.25f;
            Pipe(cord, 5, true, Enumerable.Range(0, 16).Select(i => { float a = i * MathF.Tau / 16f; return V(shift + wide * MathF.Cos(a), y + high * MathF.Cos(a), MathF.Sign(z) * ((back - front) / 2f + (back + front) / 2f * MathF.Sin(a))); }).ToArray());
        }
    }

    /// <summary>A flag on a pole. It stands inside a railing at z = 0 and leans out over it, the court on the user's side; or upright, tied to the rail behind the last row of the stands.</summary>
    void Flag(Vector4 team, int seed, bool upright = false)
    {
        In(Roll(4f * (R(seed, 1) - 0.5f)) * (upright ? Move(0f, 0.0005f, 0f) : Tip(-7f) * Move(0f, 0.0018f, 0.169f)), () =>
        {
            On(Mat.Wood, Maple); Bar(V(0f, 0f, 0f), V(0f, 2.65f, 0f), 0.014f, 10); On(Mat.Steel, Brass); m.Ball(P(0f, 2.67f, 0f), 0.024f, 14, 9); const float w = 1.15f, h = 0.76f; Vector3 At(float u, float v) => V(u * w * (0.84f + 0.1f * v), 2.6f - h * (1f - v) - 0.24f * u * u * (1.2f - 0.4f * v), 0.09f * MathF.Sin(u * 8f + v * 1.6f + seed) * MathF.Sqrt(u + 0.02f)); int nx = Rough ? 10 : 30, ny = Rough ? 6 : 14;
            Corner C(int i, int j, int face) { float u = i / (float)nx, v = j / (float)ny; Vector3 du = At(MathF.Min(1f, u + 0.015f), v) - At(MathF.Max(0f, u - 0.015f), v), dv = At(u, MathF.Min(1f, v + 0.02f)) - At(u, MathF.Max(0f, v - 0.02f)); return new(P(At(u, v)), D(Vector3.Normalize(Vector3.Cross(dv, du))) * face, new Vector2(u * 3f, v * 2f)); }
            for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) { float v = (j + 0.5f) / ny; On(Mat.Cloth, v > 0.36f && v < 0.64f ? Snowy : team); foreach (int f in Two) m.Quad(C(i, j, f), C(i + 1, j, f), C(i + 1, j + 1, f), C(i, j + 1, f), D(-Z) * f); }
            Fine(() => { On(Mat.Cloth, Snowy); if (upright) { Lashing(1.0325f, 0.038f, 0.024f); Lashing(0.2725f, 0.038f, 0.014f); } else Lashing(1.0113f, -0.0461f, 0.032f); });
        });
    }
}
