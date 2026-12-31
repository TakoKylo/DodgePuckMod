using System.Numerics;
using static Model;

/// <summary>
/// The volleyball court, put up in the middle of the hall while that is played: walls to play the ball off, a net from one to the
/// other, netting above, and what teams and umpire need beside it. It is a bundle of its own ("volley" in Program.cs). It is made in
/// the size the mod comes with. For other sizes the mod stretches the walls and the net, and moves what stands beside them.
/// </summary>
sealed partial class Hall
{
    /// <summary>From the middle to the walls, and how high their panes, the netting above them and the net are.</summary>
    public const float VolleyX = 9f, VolleyZ = 14f, VolleyPanes = 6f, VolleyTop = 10.3f, VolleyNet = 2.2f;
    /// <summary>Where the panes begin, and the joint between their two rows.</summary>
    const float PanesFrom = 1.33f, PanesMiddle = 3.66f;
    /// <summary>What the parts are called that don't come in two versions.</summary>
    public static readonly string[] VolleyParts = ["Walls", "Netting", "Net"];
    /// <summary>What the names of the things beside the court begin with.</summary>
    public const string VolleyThings = "volley ";

    static readonly Vector4 Post = Rgb(62, 70, 84, 1f), Channel = Rgb(92, 99, 110, 1.1f), Joint = Rgb(30, 33, 38);

    public void Volleyball()
    {
        m.Own = "Walls";
        foreach (int s in Two)
        {
            VolleyWall(new Wall(V(s * VolleyX, 0f, 0f), V(0f, 0f, -s), V(-s, 0f, 0f)), VolleyZ, 10, s, s < 0 ? [2, 7] : [], [-8.4f, -2.8f, 2.8f, 8.4f]);
            VolleyWall(new Wall(V(0f, 0f, s * VolleyZ), V(s, 0f, 0f), V(0f, 0f, -s)), VolleyX, 6, s * 2, [], [-3f, 3f]);
            foreach (int e in Two) VolleyCorner(s, e);
        }
        m.Own = "Netting"; VolleyNetting();
        m.Own = "Net"; VolleyNetItself();
        m.Own = null; m.Split = Split; m.LetsLightBy = false;
        BesideVolley();
    }

    // ---- walls ----

    /// <summary>One wall: "half" to either side, so many panes wide. doors: which panes have one under them. struts: at which posts.</summary>
    void VolleyWall(Wall w, float half, int panes, int number, int[] doors, float[] struts)
    {
        float wide = 2f * half / panes; int seed = 400 + number * 40;

        // Kick board and pads as around the hall's own court, in the colour of the half they stand in
        for (int i = 0; i < panes; i++)
        {
            float from = -half + i * wide; bool door = doors.Contains(i); float[] cut = door ? [0f, 0.8f, wide - 0.8f, wide] : [0f, wide / 2f, wide];
            for (int k = 0; k + 1 < cut.Length; k++)
            {
                float r0 = from + cut[k], r1 = from + cut[k + 1], z = w.At((r0 + r1) / 2f, 0f, 0f).Z; int n = i * 3 + k;
                Use(Mat.Paint, Vary(Gold, n, 61 + number, 0.05f)); On(w, r0 + 0.002f, 0f, -0.11f, r1 - 0.002f, 0.2f, 0f, 0.006f);
                Use(Mat.Vinyl, Vary(Team(z > 0f ? 1 : -1), n, 71 + number, 0.06f), null, 0.5f); Pad(w, r0 + 0.007f, 0.212f, r1 - 0.007f, WallY - 0.008f, 0.11f, seed + n * 7);
            }
            if (door) VolleyDoor(w, from + cut[1], from + cut[2]);
        }
        // Behind them, for the joints and the corners, and the sheet on the outside
        Use(Mat.Paint, Dark); Panel(w, -half - 0.11f, 0f, half + 0.11f, WallY, -0.112f);
        var outside = new Wall(w.At(0f, 0f, -0.14f), -w.R, -w.N); Use(Mat.Paint, Slate, null, 0.7f); Panel(outside, -half - 0.14f, 0f, half + 0.14f, WallY);
        // The channel the panes stand in, and one along their top
        bool side = panes == 10; float past = side ? 0.14f : 0f;
        Use(Mat.Steel, Channel); On(w, -half - past, WallY - 0.012f, -0.142f, half + past, PanesFrom, 0f, 0.005f, Side.All & ~(Side.Left | Side.Right));
        On(w, -half - (side ? 0.04f : 0f), VolleyPanes - 0.035f, -0.036f, half + (side ? 0.04f : 0f), VolleyPanes + 0.02f, 0.004f, 0.004f, side ? Side.All : Side.All & ~(Side.Left | Side.Right));

        // Panes in two rows
        float[] rows = [PanesFrom, PanesMiddle, VolleyPanes - 0.035f];
        for (int i = 0; i < panes; i++) for (int k = 0; k < 2; k++)
        {
            float r = -half + i * wide; Use(Mat.Clear, new Vector4(wide / 2f, (rows[k + 1] - rows[k]) / 2f, R(seed + i, k), 1.1f), null, 0f); m.LetsLightBy = true;
            m.Flat(w.At(r, rows[k], 0f), w.At(r, rows[k + 1], 0f), w.At(r + wide, rows[k + 1], 0f), w.At(r + wide, rows[k], 0f), w.N); m.LetsLightBy = false;
        }
        Use(Mat.Rubber, Joint, null, 1.2f); On(w, -half, PanesMiddle - 0.007f, -0.016f, half, PanesMiddle + 0.007f, 0.0015f, 0f, Side.All & ~(Side.Left | Side.Right));
        for (int i = 1; i < panes; i++) { float r = -half + i * wide; On(w, r - 0.007f, PanesFrom, -0.016f, r + 0.007f, rows[2], 0.0018f, 0f, Side.All & ~(Side.Top | Side.Bottom)); }

        // Posts on the outside. Each holds the panes around it by their corners
        for (int i = 1; i < panes; i++)
        {
            float r = -half + i * wide; VolleyPost(w, r);
            Spider(w, r, PanesFrom, false, true); Spider(w, r, PanesMiddle, true, true); Spider(w, r, VolleyPanes - 0.035f, true, false);
        }
        // Rails from post to post
        foreach (float u in new[] { PanesMiddle, VolleyPanes - 0.04f }) for (int i = 0; i < panes; i++)
        {
            float r = -half + i * wide; Use(Mat.Paint, Post); On(w, i == 0 ? r - 0.15f : r + 0.039f, u - 0.025f, -0.235f, i == panes - 1 ? r + wide + 0.15f : r + wide - 0.039f, u + 0.025f, -0.185f, 0.004f, Side.All & ~(Side.Left | Side.Right));
        }
        foreach (float r in struts) VolleyStrut(w, r);
    }

    /// <summary>A steel post with its foot plate bolted down, a cap on top.</summary>
    void VolleyPost(Wall w, float r)
    {
        Use(Mat.Paint, Post); On(w, r - 0.04f, FloorY, -0.26f, r + 0.04f, VolleyPanes + 0.03f, -0.16f, 0.006f, Side.All & ~Side.Bottom);
        On(w, r - 0.044f, VolleyPanes + 0.03f, -0.264f, r + 0.044f, VolleyPanes + 0.038f, -0.156f, 0.003f, Side.All);
        VolleyFoot(w.At(r, FloorY + 0.006f, -0.27f), 0.24f, 0.22f, w);
    }

    /// <summary>A plate on the floor with a bolt in each corner.</summary>
    void VolleyFoot(Vector3 at, float along, float deep, Wall w)
    {
        Use(Mat.Paint, Post, null, 0f); m.Oriented(at, w.R, Y, w.N, new(along / 2f, 0.006f, deep / 2f), 0.003f, Side.All & ~Side.Bottom);
        Use(Mat.Steel, Plated, null, 0f); foreach (int a in Two) foreach (int b in Two)
        {
            var o = at + w.R * (a * (along / 2f - 0.034f)) + w.N * (b * (deep / 2f - 0.03f)) + Y * 0.006f;
            m.Lathe(o, Y, [new(0.017f, 0f), new(0.017f, 0.0025f), new(0.017f, 0.0025f), new(0f, 0.0025f)], 14); m.Lathe(o + Y * 0.0025f, Y, [new(0.0125f, 0f), new(0.0125f, 0f), new(0.0125f, 0.009f), new(0.0105f, 0.0105f), new(0f, 0.0105f)], 6); m.Lathe(o + Y * 0.012f, Y, [new(0.0062f, 0f), new(0.0062f, 0.012f), new(0f, 0.0135f)], 8);
        }
    }

    /// <summary>What holds the corners of the panes that meet at a post: an arm to each, with a flat steel button on the inside.</summary>
    void Spider(Wall w, float r, float u, bool down, bool up)
    {
        const float off = 0.15f; Use(Mat.Steel, Plated, null, 0f);
        m.Lathe(w.At(r, u + (down ? 0f : 0.15f) - (up ? 0f : 0.15f), -0.162f), w.N, [new(0.036f, 0f), new(0.036f, 0.03f), new(0.03f, 0.042f), new(0.012f, 0.048f), new(0f, 0.049f)], 14);
        foreach (int e in Two) foreach (int v in Two)
        {
            if (v < 0 ? !down : !up) continue;
            Vector3 hub = w.At(r, u + (down ? 0f : 0.15f) - (up ? 0f : 0.15f), -0.135f), elbow = w.At(r + e * (off - 0.02f), u + v * off, -0.085f), pane = w.At(r + e * off, u + v * off, 0f);
            m.Tube([hub, elbow + w.N * 0.004f, pane - w.N * 0.03f], 0.0115f, 6, false, false, i => i == 0 ? 1.35f : 1f);
            m.Lathe(pane - w.N * 0.034f, w.N, [new(0f, 0f), new(0.029f, 0.001f), new(0.029f, 0.014f)], 10);
            VolleyButton(pane, w.N);
        }
    }

    /// <summary>A flat steel button on the inside of a pane, with the hole for its key.</summary>
    void VolleyButton(Vector3 at, Vector3 n)
    {
        m.Lathe(at, n, [new(0.03f, 0f), new(0.0275f, 0.0046f), new(0.0275f, 0.0046f), new(0f, 0.0054f)], 14);
        var tint = m.Tint; Use(Mat.Rubber, Rgb(18, 19, 21), null, 0f); m.Lathe(at + n * 0.0056f, n, [new(0.0085f, -0.0004f), new(0f, 0.0001f)], 6); Use(Mat.Steel, tint, null, 0f);
    }

    /// <summary>A strut from a post down to the floor, held at both ends by a bolt between two ears, and a tie to it halfway.</summary>
    void VolleyStrut(Wall w, float r)
    {
        const float high = 4.3f, reach = 1.95f; Vector3 top = w.At(r, high, -0.315f), foot = w.At(r, FloorY + 0.075f, -reach), way = Vector3.Normalize(foot - top);
        Use(Mat.Paint, Post, null, 0.8f); m.Beam(top, foot, 0.06f, 0.06f, 0.006f); float t = (high - 1.9f) / (high - FloorY - 0.075f); var middle = Vector3.Lerp(top, foot, t); m.Beam(w.At(r, 1.9f, -0.26f), middle, 0.045f, 0.045f, 0.005f);
        VolleyFoot(w.At(r, FloorY + 0.006f, -reach), 0.24f, 0.24f, w); m.Split = 0f; Use(Mat.Paint, Post, null, 0f);
        foreach (int s in Two) { m.Oriented(foot + w.R * (s * 0.036f) - Y * 0.015f, w.R, Y, w.N, new(0.004f, 0.052f, 0.045f), 0.003f); m.Oriented(top + w.R * (s * 0.036f) + w.N * 0.012f, w.R, Y, w.N, new(0.004f, 0.06f, 0.045f), 0.003f); }
        Use(Mat.Steel, Plated, null, 0f); foreach (var at in new[] { foot, top }) foreach (int s in Two) m.Lathe(at + w.R * (s * 0.04f), w.R * s, [new(0.016f, 0f), new(0.016f, 0.0025f), new(0.0125f, 0.0025f), new(0.0125f, 0.0025f), new(0.0125f, 0.011f), new(0f, 0.012f)], 6);
    }

    /// <summary>A door as wide as the pad on it, with a frame around its pane. It opens outwards.</summary>
    void VolleyDoor(Wall w, float r0, float r1)
    {
        const float top = 2.34f, frame = 0.05f; var alu = Rgb(168, 174, 182, 1.1f);
        // The gaps around it
        Use(Mat.Rubber, Rgb(12, 13, 15), null, 0f); foreach (float r in new[] { r0, r1 }) On(w, r - 0.006f, FloorY, -0.12f, r + 0.006f, top, 0.0024f, 0f, Side.Front | Side.Left | Side.Right);
        On(w, r0 - 0.006f, top - 0.006f, -0.03f, r1 + 0.006f, top + 0.006f, 0.0024f, 0f, Side.Front | Side.Top | Side.Bottom);
        Use(Mat.Steel, alu, null, 0f); On(w, r0 + 0.007f, WallY - 0.004f, -0.05f, r0 + frame, top - 0.007f, 0.004f, 0.003f, Side.All); On(w, r1 - frame, WallY - 0.004f, -0.05f, r1 - 0.007f, top - 0.007f, 0.004f, 0.003f, Side.All);
        On(w, r0 + frame, WallY - 0.004f, -0.05f, r1 - frame, PanesFrom + 0.03f, 0.0038f, 0.003f, Side.All & ~(Side.Left | Side.Right)); On(w, r0 + frame, top - frame, -0.05f, r1 - frame, top - 0.007f, 0.0038f, 0.003f, Side.All & ~(Side.Left | Side.Right));
        // A ring to pull at, let into the frame, and outside a lever on its plate, and hinges
        In(Stand(w.At(r1 - 0.0285f, 1.62f, 0.004f), -w.N), () => { On(Mat.Steel, Chrome); Panel(0f, 0f, 0.034f, 0.11f, 0.016f, -0.0025f, 0f, 0.001f, false); On(Mat.Rubber, Rgb(16, 17, 20)); Panel(0f, 0f, 0.022f, 0.09f, 0.0105f, -0.0028f, -0.0026f, 0f, false); });
        In(Stand(w.At(r1 - 0.0285f, 1.12f, -0.142f), w.N), () =>
        {
            On(Mat.Steel, Chrome); Panel(0f, 0f, 0.04f, 0.2f, 0.012f, -0.006f, 0f, 0.002f, false); Turned(V(0f, 0.03f, -0.006f), -Z, 16, V(0.012f, 0f), V(0.012f, 0.03f), V(0.009f, 0.036f)); Pipe(0.009f, 10, false, Smooth(4, V(0f, 0.03f, -0.036f), V(-0.02f, 0.03f, -0.046f), V(-0.06f, 0.03f, -0.047f), V(-0.12f, 0.028f, -0.045f))); Turned(V(0f, -0.05f, -0.006f), -Z, 14, V(0.0085f, 0f), V(0.0085f, 0.004f), V(0f, 0.0045f));
        });
        foreach (float y in new[] { 0.32f, 1.05f, 2.1f }) In(Stand(w.At(r0, y, y > PanesFrom ? -0.05f : -0.142f), w.N), () => { On(Mat.Steel, Plated); foreach (int s in Two) Panel(s * 0.03f, 0f, 0.045f, 0.1f, 0.006f, -0.004f, 0f, 0.001f, false); Bar(V(0f, -0.05f, -0.006f), V(0f, 0.05f, -0.006f), 0.0085f, 12); });
    }

    /// <summary>Where two walls meet: a stronger post outside, what closes the pads' corner, and a mast for the netting.</summary>
    void VolleyCorner(int sx, int sz)
    {
        float x = sx * (VolleyX + 0.21f), z = sz * (VolleyZ + 0.21f); Vector3 At(float y) => new(x, y, z);
        Use(Mat.Paint, Post); m.Box(new(x - 0.06f, FloorY, z - 0.06f), new(x + 0.06f, VolleyPanes + 0.05f, z + 0.06f), 0.008f, Side.All & ~Side.Bottom);
        var w = new Wall(V(sx * VolleyX, 0f, 0f), V(0f, 0f, -sx), V(-sx, 0f, 0f)); VolleyFoot(new(x, FloorY + 0.006f, z), 0.28f, 0.28f, w);
        // The mast, and at its top the ring the netting's corner is tied to
        Use(Mat.Paint, Post, null, 1.4f); m.Rod(At(VolleyPanes + 0.05f), At(VolleyTop + 0.06f), 0.03f, 14); m.Split = 0f; m.Lathe(At(VolleyPanes + 0.05f), Y, [new(0.056f, 0f), new(0.056f, 0.012f), new(0.04f, 0.02f), new(0.04f, 0.12f), new(0.031f, 0.13f)], 16); m.Lathe(At(VolleyTop + 0.06f), Y, [new(0.034f, -0.02f), new(0.034f, 0.006f), new(0.022f, 0.018f), new(0f, 0.022f)], 14);
        // In the corner itself, between the panes
        Use(Mat.Rubber, Joint, null, 1.4f); m.Rod(new(sx * (VolleyX - 0.004f), PanesFrom, sz * (VolleyZ - 0.004f)), new(sx * (VolleyX - 0.004f), VolleyPanes - 0.036f, sz * (VolleyZ - 0.004f)), 0.011f, 8);
        // The panes' last corners, held from this post
        Use(Mat.Steel, Plated, null, 0f); foreach (float u in new[] { PanesFrom + 0.15f, PanesMiddle - 0.15f, PanesMiddle + 0.15f, VolleyPanes - 0.185f }) foreach (bool along in new[] { true, false })
        {
            Vector3 n = along ? V(-sx, 0f, 0f) : V(0f, 0f, -sz), pane = along ? new(sx * VolleyX, u, sz * (VolleyZ - 0.15f)) : new(sx * (VolleyX - 0.15f), u, sz * VolleyZ), hub = At(u) + (along ? V(0f, 0f, -sz * 0.05f) : V(-sx * 0.05f, 0f, 0f));
            m.Tube([hub, pane - n * 0.08f, pane - n * 0.03f], 0.0115f, 6);
            m.Lathe(pane - n * 0.034f, n, [new(0f, 0f), new(0.029f, 0.001f), new(0.029f, 0.014f)], 10);
            VolleyButton(pane, n);
        }
    }

    // ---- netting ----

    /// <summary>What keeps the ball in above the panes, and over the court. Its places are metres; those of the top begin at 100, so that the shader can tell.</summary>
    void VolleyNetting()
    {
        Use(Mat.Net, Rgb(214, 216, 212), null, 2.4f); const float low = VolleyPanes + 0.02f;
        foreach (int s in Two)
        {
            m.Quad(new(new(s * VolleyX, low, -VolleyZ), V(-s, 0f, 0f), new(-VolleyZ, low)), new(new(s * VolleyX, low, VolleyZ), V(-s, 0f, 0f), new(VolleyZ, low)), new(new(s * VolleyX, VolleyTop, VolleyZ), V(-s, 0f, 0f), new(VolleyZ, VolleyTop)), new(new(s * VolleyX, VolleyTop, -VolleyZ), V(-s, 0f, 0f), new(-VolleyZ, VolleyTop)), V(-s, 0f, 0f));
            m.Quad(new(new(-VolleyX, low, s * VolleyZ), V(0f, 0f, -s), new(-VolleyX, low)), new(new(VolleyX, low, s * VolleyZ), V(0f, 0f, -s), new(VolleyX, low)), new(new(VolleyX, VolleyTop, s * VolleyZ), V(0f, 0f, -s), new(VolleyX, VolleyTop)), new(new(-VolleyX, VolleyTop, s * VolleyZ), V(0f, 0f, -s), new(-VolleyX, VolleyTop)), V(0f, 0f, -s));
        }
        Corner C(float x, float z) => new(new(x, VolleyTop, z), -Y, new(x, z + 100f)); m.Quad(C(-VolleyX, -VolleyZ), C(VolleyX, -VolleyZ), C(VolleyX, VolleyZ), C(-VolleyX, VolleyZ), -Y);

        // Steel cable around its upper edge and across it, tied to the masts and hung from the trusses
        Use(Mat.Steel, Plated, null, 0f); Vector3 At(float x, float z) => new(x, VolleyTop, z); void Wire(Vector3 a, Vector3 b, float r = 0.005f) => m.Rod(a, b, r, 5);
        foreach (int s in Two) { Wire(At(s * VolleyX, -VolleyZ), At(s * VolleyX, VolleyZ), 0.006f); Wire(At(-VolleyX, s * VolleyZ), At(VolleyX, s * VolleyZ), 0.006f); Wire(At(-VolleyX, LampZ(s < 0 ? 4 : 5)), At(VolleyX, LampZ(s < 0 ? 4 : 5))); Wire(At(s * 3f, -VolleyZ), At(s * 3f, VolleyZ)); foreach (int e in Two) Wire(At(s * VolleyX, e * VolleyZ), At(s * (VolleyX + 0.21f), e * (VolleyZ + 0.21f))); }
        foreach (float x in new[] { -VolleyX, -3f, 3f, VolleyX })
        {
            foreach (int row in new[] { 4, 5 }) Hung(At(x, LampZ(row)), new(x, ChordLow, LampZ(row)));
            foreach (int row in new[] { 3, 6 }) Hung(At(x, MathF.Sign(LampZ(row)) * VolleyZ), new(x, ChordLow, LampZ(row)));
        }
        // A turnbuckle in each, and a band around the truss
        void Hung(Vector3 from, Vector3 to)
        {
            var way = Vector3.Normalize(to - from); Use(Mat.Steel, Plated, null, 0f); Wire(from, to, 0.004f); m.Lathe(from + way * 0.3f, way, [new(0.004f, 0f), new(0.011f, 0.012f), new(0.011f, 0.15f), new(0.004f, 0.162f)], 8); m.Lathe(from - way * 0.02f, way, [new(0f, 0f), new(0.012f, 0.006f), new(0.012f, 0.03f), new(0f, 0.036f)], 8);
        }
    }

    // ---- the net ----

    /// <summary>
    /// From wall to wall and down to the floor. Everything that is sewn onto it is drawn by its shader (VolleyNet), and so it swings
    /// with it. What is here: a sheet of small squares, its places in metres, and the rails on the walls that it is laced to.
    /// </summary>
    void VolleyNetItself()
    {
        const float edge = VolleyX - 0.09f, low = FloorY + 0.012f; Use(Mat.Net, White, null, 0.24f);
        Corner C(float x, float y) => new(new(x, y, 0f), -Z, new(x, y)); m.Quad(C(-edge, low), C(edge, low), C(edge, VolleyNet), C(-edge, VolleyNet), -Z);
        foreach (int s in Two) In(Stand(V(s * VolleyX, 0f, 0f), X * s), () =>
        {
            // A rail with a slot, screwed to the wall, and in it two sliders that hold the cords along the top and the middle of the net
            On(Mat.Steel, Alu); const float top = VolleyNet + 0.16f; foreach (int e in Two) Block(e * 0.032f, FloorY, -0.03f, e * 0.009f, top, 0f, 0.003f); On(Mat.Rubber, Coal); Block(-0.01f, FloorY, -0.008f, 0.01f, top, -0.006f); On(Mat.Paint, Coal); Block(-0.034f, top, -0.032f, 0.034f, top + 0.012f, 0f, 0.003f);
            foreach (float y in new[] { VolleyNet - 0.035f, 1.195f, 0.1f })
            {
                On(Mat.Paint, Yellow); Block(-0.026f, y - 0.05f, -0.046f, 0.026f, y + 0.05f, -0.03f, 0.004f); On(Mat.Rubber, Coal); Turned(V(0f, y + 0.03f, -0.046f), -Z, 12, V(0.012f, 0f), V(0.012f, 0.016f), V(0.009f, 0.02f), V(0f, 0.02f));
                On(Mat.Steel, Chrome); Pipe(0.004f, 8, true, Enumerable.Range(0, 14).Select(k => V(0f, y - 0.012f + 0.016f * MathF.Sin(k * MathF.Tau / 14f), -0.058f + 0.014f * MathF.Cos(k * MathF.Tau / 14f))).ToArray());
            }
            // The cord it is laced on with, up and down between the rail and the net's edge
            On(Mat.Cloth, Rope); var cord = new List<Vector3>(); const int turns = 13; for (int k = 0; k <= turns; k++) { float y = 0.1f + (VolleyNet - 0.16f) * k / turns; cord.Add(V(0.006f, y, -0.034f)); if (k < turns) cord.Add(V(-0.006f, y + (VolleyNet - 0.16f) * 0.5f / turns, -0.112f)); } Pipe(0.0032f, 5, false, cord.ToArray());
            On(Mat.Steel, Brassy); for (int k = 0; k < turns; k++) { float y = 0.1f + (VolleyNet - 0.16f) * (k + 0.5f) / turns; foreach (int e in Two) Turned(V(0.004f * e, y, -0.112f), X * e, 10, V(0.0045f, 0f), V(0.0045f, 0.001f), V(0.0085f, 0.001f), V(0.0085f, -0.001f)); }
        });
    }

    // ---- beside the court ----

    void BesideVolley()
    {
        void At(string name, float x, float z, Vector3 away, float turn, float middle, Action what) => In(Turn(turn) * Stand(V(x, FloorY, z), away), () => Group(VolleyThings + name, P(0f, middle, 0f), () => Twice(what)));
        At("umpire", VolleyX + 1.02f, 0f, -X, 0f, 1.1f, UmpireChair);
        At("score", -VolleyX - 1.05f, 0f, -X, 0f, 1f, FlipScore);
        At("bench blue", -VolleyX - 2.95f, 6.2f, -X, 2f, 0.4f, () => TeamBenchWith(1, Rgb(36, 74, 170))); At("bench red", -VolleyX - 2.95f, -6.2f, -X, -3f, 0.4f, () => TeamBenchWith(5, Rgb(176, 36, 40)));
        At("cart", VolleyX + 1.55f, 5.6f, X, 7f, 0.6f, () => VolleyCart(3)); At("cart far", VolleyX + 1.5f, -5.4f, X, -11f, 0.6f, () => VolleyCart(8));
        At("balls", VolleyX + 0.9f, 10.1f, X, 0f, 0.1f, () => { Loose(Ball.Kind.Volley, 0f, 0f, 0f, 21); Loose(Ball.Kind.Volley, 0.34f, 0f, 0.42f, 22); });
        At("ball west", -VolleyX - 0.62f, -10.2f, -X, 0f, 0.1f, () => Loose(Ball.Kind.Volley, 0f, 0f, 0f, 23));
        At("water", -VolleyX - 2.9f, 1.7f, -X, 0f, 0.4f, () => { In(Turn(12f), () => BottleCarrier(Rgb(36, 74, 170))); In(Move(0.7f, 0f, 0.1f), () => Bin(true, 4)); });
        At("cones", VolleyX + 1.3f, 12.1f, X, 0f, 0.3f, () => ConeStack(5, 8));
        foreach (int s in Two) { int end = s; In(Stand(V(0f, 0f, end * HL), V(0f, 0f, end)), () => Group(VolleyThings + (end > 0 ? "banner blue" : "banner red"), P(0f, BannerTop, -0.13f), () => Twice(() => VolleyBanner(end)))); }
    }

    /// <summary>Where the banners hang from. That is the middle of their group, so that the mod can let them roll down.</summary>
    const float BannerTop = PadsY + 0.03f;

    /// <summary>What hangs over the other game's name on the pads of an end wall: canvas with the letters sewn on, tied by its eyelets to hooks in the lath above.</summary>
    void VolleyBanner(int end)
    {
        const float half = 4.95f, high = PadsY - 0.045f, low = 0.38f, tied = half - 0.06f; const int eyes = 10; float each = 2f * tied / (eyes - 1); var team = end > 0 ? Rgb(28, 50, 118) : Rgb(158, 30, 34); var word = "VOLLEYBALL".Select(c => Outline.Text(c.ToString(), "Graduate", 0f, 5)).ToArray(); const float gap = 0.17f; float long_ = word.Sum(l => l.Size.X) + gap * (word.Length - 1), size = MathF.Min(0.98f, 8.4f / long_);
        // It sags between its eyelets, and doesn't lie quite flat on the pads
        Vector3 At(float x, float y, float off)
        {
            float t = (high - y) / (high - low), f = (x + tied) / each; f -= MathF.Floor(f); float sag = MathF.Abs(x) > tied ? 0f : 4f * f * (1f - f);
            return V(x, y - 0.026f * sag * MathF.Pow(1f - t, 3f), -0.136f - off - 0.007f * sag * MathF.Pow(1f - t, 2f) - 0.005f * MathF.Sin(x * 1.7f + 0.6f * end) * t);
        }
        void Cloth_(float x0, float y0, float x1, float y1, int across, int rows, float off) => m.Sheet(across, rows, (u, v) => P(At(x0 + (x1 - x0) * u, y0 + (y1 - y0) * v, off)), Vector2.One, D(-Z));
        On(Mat.Cloth, Rgb(234, 226, 204)); Cloth_(-half, low, half, high, Few(90), Few(12), 0f);
        On(Mat.Cloth, team); foreach (float y in new[] { low + 0.07f, high - 0.17f }) Cloth_(-half, y, half, y + 0.085f, Few(90), 1, 0.0016f);
        // The letters are of felt: flat, each as the cloth lies behind its middle
        float x = -long_ * size / 2f; foreach (var letter in word)
        {
            float wide = letter.Size.X * size, y = (high + low) / 2f - 0.012f; Vector3 o = At(x + wide / 2f, y, 0.0055f), right = Vector3.Normalize(At(x + wide, y, 0f) - At(x, y, 0f)), up = Vector3.Normalize(At(x + wide / 2f, y + 0.4f, 0f) - At(x + wide / 2f, y - 0.4f, 0f)); var middle = (letter.Min + letter.Max) / 2f;
            m.Fill(letter, p => P(o + right * ((p.X - middle.X) * size) + up * ((p.Y - middle.Y) * size)), D(Vector3.Cross(up, right)), size); x += wide + gap * size;
        }
        Fine(() =>
        {
            // Hem, eyelets, and the cords that hold them
            On(Mat.Cloth, Rgb(214, 205, 180)); foreach (int s in Two) Cloth_(s * half - 0.018f, low, s * half + 0.018f, high, 1, 12, 0.0014f); Cloth_(-half, low, half, low + 0.03f, 90, 1, 0.0014f);
            for (int i = 0; i < eyes; i++)
            {
                float at = -tied + i * each; var eye = At(at, high - 0.03f, 0f); On(Mat.Steel, Brassy); Turned(eye, -Z, 14, V(0.0085f, 0f), V(0.0085f, 0.003f), V(0.0125f, 0.0042f), V(0.0165f, 0.003f), V(0.0165f, 0f));
                On(Mat.Steel, Plated); Pipe(0.0035f, 7, false, Smooth(3, V(at, PadsY + 0.034f, -0.069f), V(at, PadsY + 0.034f, -0.1f), V(at, PadsY + 0.022f, -0.11f), V(at, PadsY + 0.024f, -0.124f), V(at, PadsY + 0.036f, -0.126f)));
                On(Mat.Cloth, Rope); Pipe(0.0035f, 6, true, V(at - 0.007f, PadsY + 0.024f, -0.117f), V(at + 0.007f, PadsY + 0.024f, -0.117f), V(at + 0.01f, PadsY - 0.03f, -0.14f), eye + V(0.004f, 0f, -0.007f), eye + V(-0.004f, 0f, -0.007f), V(at - 0.01f, PadsY - 0.03f, -0.14f));
            }
        });
    }

    /// <summary>A sling of cloth between two crossed frames on wheels, full of volleyballs. 1.1 wide.</summary>
    void VolleyCart(int seed)
    {
        const float w = 0.52f, top = 0.98f, foot = 0.142f, deep = 0.31f; var frame = Rgb(206, 210, 216, 1.1f); var cloth = Rgb(28, 58, 140);
        foreach (int a in Two) foreach (int b in Two) Castor(a * w, b * deep, 150f * R(seed + a * 3 + b, 14), b < 0, 0.9f);
        On(Mat.Paint, frame); foreach (int a in Two)
        {
            // Two bars that cross, a bolt where they do, and feet with a wheel at each end
            foreach (int b in Two) Bar(V(a * (w + b * 0.013f), foot * 0.9f, b * deep), V(a * (w + b * 0.013f), top, -b * deep), 0.0135f, 12); Bar(V(a * w, foot * 0.9f + 0.012f, -deep), V(a * w, foot * 0.9f + 0.012f, deep), 0.0125f, 10);
        }
        foreach (int b in Two) { Bar(V(-w - 0.03f, top, b * deep), V(w + 0.03f, top, b * deep), 0.0145f, 12); Bar(V(-w, foot * 0.9f + 0.012f, b * deep * 0.98f), V(w, foot * 0.9f + 0.012f, b * deep * 0.98f), 0.0125f, 10); }
        Fine(() => { On(Mat.Rubber, Coal); foreach (int a in Two) foreach (int b in Two) Turned(V(a * (w + 0.03f), top, b * deep), X * a, 12, Soft(0.003f, V(0f, -0.012f), V(0.0175f, -0.012f), V(0.0175f, 0.012f), V(0f, 0.012f))); On(Mat.Steel, Plated); foreach (int a in Two) Turned(V(a * (w + 0.027f), (foot * 0.9f + top) / 2f, 0f), X * a, 6, V(0.012f, 0f), V(0.012f, 0f), V(0.012f, 0.008f), V(0f, 0.009f)); });
        // The sling: over both upper bars, hanging nearly to the lower ones, closed at its ends
        const float low = 0.50f; float Hang(float z) { float t = MathF.Abs(z) / deep; return low + (top - low) * (0.16f * t * t + 0.84f * MathF.Pow(t, 5f)); }
        On(Mat.Cloth, cloth); m.BothSides(() => m.Sheet(Few(10), Few(22), (u, v) => { float x = (u - 0.5f) * 2f * (w - 0.05f), z = (v - 0.5f) * 2f * deep; return P(x, Hang(z) + 0.004f * MathF.Sin(x * 23f + z * 9f + seed), z); }, Vector2.One));
        foreach (int a in Two) m.BothSides(() => m.Sheet(Few(18), Few(6), (u, v) => { float z = (u - 0.5f) * 2f * deep * 0.98f, y0 = Hang(z), y1 = 0.79f + 0.12f * MathF.Pow(MathF.Abs(z) / deep, 2f); return P(a * (w - 0.05f + 0.02f * MathF.Sin(v * MathF.PI) * (1f - MathF.Abs(z) / deep)), y0 + MathF.Max(0f, y1 - y0) * v, z); }, Vector2.One));
        Fine(() => { On(Mat.Cloth, Snowy); foreach (int b in Two) for (int k = 0; k < 5; k++) { float x = -w + 0.13f + k * (2f * w - 0.26f) / 4f; Band(X, 0.045f, 0.0022f, true, Enumerable.Range(0, 14).Select(i => { float q = i * MathF.Tau / 14f; return V(x, top + 0.0175f * MathF.Sin(q), b * deep + 0.0175f * MathF.Cos(q)); }).ToArray()); } });
        // Four in the groove, four on either side over the gaps between them, three on top
        float r = Ball.Size(Ball.Kind.Volley), step = 2f * r + 0.006f; void Put(float x, float y, float z, int k) => Loose(Ball.Kind.Volley, x, y, z, seed * 31 + k);
        for (int k = 0; k < 4; k++) Put((k - 1.5f) * step, low + 0.006f, 0f, k); for (int k = 0; k < 4; k++) foreach (int b in Two) Put((k - 1.5f) * step + 0.008f * b, low + 0.162f, b * 0.142f, 4 + k * 2 + (b + 1) / 2); for (int k = 0; k < 3; k++) Put((k - 1f) * step, low + 0.318f, 0.012f * (k - 1), 12 + k);
    }
}
