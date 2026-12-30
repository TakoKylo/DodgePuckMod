using System.Numerics;
using static Model;

sealed partial class Hall
{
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
        // In the corners, behind the slit between the boards: a post up to the end wall
        Use(Mat.Paint, Dark); foreach (int e in Two) On(w, e * (HL + 0.005f), 0f, -0.255f, e * (HL + 0.12f), WallY - 0.014f, -0.005f, 0f, Side.All & ~Side.Bottom);
        // Under the boards, for the joints between them
        Use(Mat.Rubber, Rgb(40, 42, 46), null, 0f); m.Flat(w.At(-HL, FloorY - 0.002f, -0.21f), w.At(-HL, FloorY - 0.002f, 0.01f), w.At(HL, FloorY - 0.002f, 0.01f), w.At(HL, FloorY - 0.002f, -0.21f), Vector3.UnitY);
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
        On(w, -HL, WallY - 0.014f, -0.28f, HL, WallY + 0.07f, 0.02f, 0.022f, Side.All & ~(Side.Bottom | Side.Left | Side.Right));
        // From low down one can look up under it, over the pads and from the outside
        Use(Mat.Vinyl, Dim(Dark, 0.7f));
        foreach (var (a, b) in new[] { (-0.1f, 0.02f), (-0.28f, -0.255f) })
            m.Flat(w.At(-HL, WallY - 0.014f, a), w.At(-HL, WallY - 0.014f, b), w.At(HL, WallY - 0.014f, b), w.At(HL, WallY - 0.014f, a), -Vector3.UnitY);
        var outside = new Wall(new Vector3(side * (HW + 0.26f), 0f, 0f), -w.R, -inwards);
        Use(Mat.Paint, Slate, m.NewChart("side wall outside " + side, outside.At(-HL - 0.12f, 0f, 0f), outside.R * (2f * HL + 0.24f), new Vector3(0f, 1.3f, 0f), outside.N, 8f));
        Panel(outside, -HL - 0.12f, 0f, HL + 0.12f, WallY - 0.014f);
        for (int i = 0; i <= 38; i++)
        {
            Use(Mat.Paint, Steel);
            float r = -HL + i * 2f * HL / 38f;
            On(outside, r - 0.03f, 0f, 0f, r + 0.03f, WallY - 0.02f, 0.05f, 0f, Side.All & ~(Side.Back | Side.Bottom));
        }

        // The net. Its posts and ropes are in Hall.Rails.cs
        const int posts = 16;
        float net = -NetBack;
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
        Rails(side);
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
            // Its picture goes on around the edge
            Corner Edge(int kk, int corner) { var c = Make(kk, corner); float o = c.N.Z, back = MathF.Abs(Vector3.Dot(c.P - w.At(0f, 0f, 0f), w.N)) / Tile[Mat.Vinyl]; return c with { N = Vector3.Normalize(way * o + w.N * MathF.Sqrt(MathF.Max(0f, 1f - o * o)) + w.N * 1e-4f), Uv = c.Uv + (e % 2 == 1 ? new Vector2(e == 1 ? back : -back, 0f) : new Vector2(0f, e == 2 ? back : -back)) }; }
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
}
