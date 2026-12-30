using System.Numerics;

/// <summary>Cases on wheels, as things travel in that must not break.</summary>
sealed partial class Hall
{
    static readonly Vector4 Ply = Rgb(196, 158, 108, 0.7f);
    const float CaseWheels = 0.142f;

    /// <summary>A case, w wide, h high and d deep without its wheels. Its front looks at -z. word: one of the stencils, or null.</summary>
    void FlightCase(float w, float h, float d, Vector4 color, int seed, string word = null, bool wheels = true, bool open = false)
    {
        float lift = wheels ? CaseWheels : 0.013f, line = MathF.Round(h * 0.68f, 3);
        foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
            if (wheels) Castor(a * (w / 2f - 0.1f), b * (d / 2f - 0.095f), 170f * (R(seed * 5 + a + 2 * b, 11) - 0.5f), b < 0); else { On(Mat.Rubber, Coal); Disc(V(a * (w / 2f - 0.08f), 0f, b * (d / 2f - 0.08f)), Y, 0.022f, 0.015f, 0.004f, 14); }
        In(Move(0f, lift, 0f), () =>
        {
            Part(w, d, 0f, line, color, false, seed, word, open);
            if (!open) Part(w, d, line, h, color, true, seed, null, false);
            else { Packed(w, d, line); In(Move(0f, -line, -d / 2f - 0.004f) * Tip(104f) * Move(0f, line, d / 2f + 0.004f), () => Part(w, d, line, h, color, true, seed, null, true)); }
        });
    }

    /// <summary>The lower or the upper part of a case, from y0 to y1.</summary>
    void Part(float w, float d, float y0, float y1, Vector4 color, bool lid, int seed, string word, bool open)
    {
        float high = y1 - y0; const float leg = 0.03f, out_ = 0.0022f;
        for (int k = 0; k < 4; k++)
        {
            bool front = k % 2 == 0; float wide = front ? w : d, hold = high * 0.47f; var place = k switch { 0 => Stand(V(0f, y0, -d / 2f), Z), 1 => Stand(V(w / 2f, y0, 0f), -X), 2 => Stand(V(0f, y0, d / 2f), -Z), _ => Stand(V(-w / 2f, y0, 0f), X) }; int side = k; if (front && k == 2 && open) continue;
            In(place, () =>
            {
                float[] latches = side == 2 ? [] : !front ? wide > 0.66f ? [0f] : [] : wide > 0.8f ? [-0.29f * wide, 0.29f * wide] : [0f], handles = lid || front && wide < 1f || !front && high < 0.24f ? [] : [0f]; var holes = new List<Vector4>(); float at = lid ? 0.033f : high - 0.047f, deep = 0.013f;
                foreach (float x in latches) holes.Add(new(x - 0.044f, at - (lid ? 0.018f : 0.03f), x + 0.044f, at + (lid ? 0.018f : 0.03f))); foreach (float x in handles) holes.Add(new(x - 0.076f, hold - 0.056f, x + 0.076f, hold + 0.056f));
                On(Mat.Paint, color); Board(-wide / 2f, 0f, wide / 2f, high, 0f, Rough ? [] : holes.ToArray()); foreach (var o in holes) Dish(o, deep);
                // Where the lid meets the rest: a rail on either side of a gap
                On(Mat.Steel, Alu); float rail = lid ? 0.0007f : high - 0.0127f; Block(-wide / 2f + 0.004f, rail, -0.0028f, wide / 2f - 0.004f, rail + 0.012f, 0f, 0.0006f, Model.Side.All & ~Model.Side.Front);
                foreach (float x in latches) if (lid) Fine(() => { On(Mat.Steel, Plated); Block(x - 0.017f, at - 0.012f, 0.004f, x + 0.017f, at + 0.006f, deep, 0.0015f); }); else Butterfly(x, at, deep, high); foreach (float x in handles) Handle(x, hold, deep);
                if (word != null && front) { float room = wide / 2f - (handles.Length > 0 ? 0.095f : 0f) - 0.04f, tall = MathF.Min(MathF.Min(0.1f, high * 0.24f), (room - 0.03f) / Wide("case " + word)); Painted("case " + word, P(-wide / 2f + 0.035f + room / 2f, high * 0.36f, -0.0007f), D(X), D(Y), tall, Rgb(228, 230, 232), 0.5f); } if (!lid) Fine(() => Stickers(side, wide, high, seed));
                Fine(() => { On(Mat.Steel, Plated); int n = (int)(wide / 0.135f); for (int i = 1; i < n; i++) { float x = -wide / 2f + wide * i / n; Screw(x, lid ? high - 0.017f : 0.017f, -out_, -Z, 0.0042f, 6); } int m2 = Math.Max(1, (int)(high / 0.13f)); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < m2; i++) Screw(e * (wide / 2f - 0.017f), high * (i + (lid ? 0.35f : 0.6f)) / m2, -out_, -Z, 0.0042f, 6); });
            });
        }
        // Its back, plain
        if (open) In(Stand(V(0f, y0, d / 2f), -Z), () => { On(Mat.Paint, color); Board(-w / 2f, 0f, w / 2f, high, 0f); On(Mat.Steel, Plated); foreach (float x in new[] { -0.3f * w, 0.3f * w }) Block(x - 0.05f, lid ? 0f : high - 0.035f, -0.004f, x + 0.05f, lid ? 0.035f : high, 0f, 0.001f); });
        // Below or above
        On(Mat.Paint, color); if (!lid) Block(-w / 2f, y0, -d / 2f, w / 2f, y0 + 0.01f, d / 2f, 0f, Model.Side.Bottom);
        else In(Tip(90f) * Move(0f, y1, 0f), () =>
        {
            // Four dishes for the wheels of the next case
            float a = w / 2f - 0.1f, b = d / 2f - 0.095f; bool dishes = w > 0.95f && d > 0.55f; var holes = new List<Vector4>(); if (dishes) foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) holes.Add(new(i * a - 0.056f, j * b - 0.045f, i * a + 0.056f, j * b + 0.045f)); On(Mat.Paint, color); Board(-w / 2f, -d / 2f, w / 2f, d / 2f, 0f, Rough ? [] : holes.ToArray()); foreach (var o in holes) Dish(o, 0.018f, 0.011f); if (R(seed, 12) > 0.45f) Fine(() => Small(R(seed, 13) > 0.5f ? "s fragile" : "s up", V(0.06f * w, 0.02f, -0.0006f), V(1f, 0.08f, 0f), V(-0.08f, 1f, 0f), R(seed, 13) > 0.5f ? 0.2f : 0.12f));
        });
        // Edges of aluminium, corners with a ball in them
        On(Mat.Steel, Alu); float t = out_; Vector2[] angle = [new(-leg, 0f), new(-leg, t), new(-0.004f, t), new(0f, 0.0012f), new(t, -0.004f), new(t, -leg), new(0f, -leg)]; void Edge(Vector3 from, Vector3 to, Vector3 na, Vector3 nb) => m.Extrude(P(from), P(to), D(na), D(nb), angle, false);
        foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Edge(V(a * w / 2f, y0 + (lid ? 0.0007f : 0f), b * d / 2f), V(a * w / 2f, y1 - (lid ? 0f : 0.0007f), b * d / 2f), X * a, Z * b); float y = lid ? y1 : y0; var up = lid ? Y : -Y; foreach (int b in new[] { -1, 1 }) { Edge(V(-w / 2f, y, b * d / 2f), V(w / 2f, y, b * d / 2f), Z * b, up); Edge(V(b * w / 2f, y, -d / 2f), V(b * w / 2f, y, d / 2f), X * b, up); }
        foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { On(Mat.Steel, Plated); m.Ball(P(a * (w / 2f - 0.012f), y - up.Y * 0.012f, b * (d / 2f - 0.012f)), 0.0225f, Few(12), Few(7)); var tip = V(a * w / 2f, y, b * d / 2f); Vector3[] way = [X * a, up, Z * b]; for (int i = 0; i < 3; i++) { Vector3 n = way[i], p = way[(i + 1) % 3], q = way[(i + 2) % 3], c = tip - (p + q) * 0.0245f; Cut(Rounded(0.056f, 0.056f, 0.016f, 2), P(c), D(p), D(q), D(n), 0.0005f, 0.0042f, 0.0008f, false, true); Fine(() => { foreach (var o in new[] { p * -0.018f + q * 0.012f, q * -0.018f + p * 0.012f }) { var s = c + o + n * 0.0042f; Screw(s.X, s.Y, s.Z, n, 0.0038f, 6); } }); } }
        // Open: the edge of the plywood, and what it is lined with
        if (!open) return; In(lid ? Tip(-90f) * Move(0f, y0, 0f) : Tip(90f) * Move(0f, y1, 0f), () => { const float ply = 0.0115f; Vector4 o = new(-w / 2f + ply, -d / 2f + ply, w / 2f - ply, d / 2f - ply); On(Mat.Wood, Ply); Board(-w / 2f, -d / 2f, w / 2f, d / 2f, 0f, o); On(Mat.Cloth, Rgb(40, 42, 48)); Hollow(o.X, o.Y, o.Z, o.W, 0f, lid ? high - 0.012f : 0.05f, lid); });
        if (lid) In(Tip(-90f) * Move(0f, y0, 0f), () => { On(Mat.Rubber, Rgb(30, 31, 34)); Plate2(-w / 2f + 0.03f, -d / 2f + 0.03f, w / 2f - 0.03f, d / 2f - 0.03f, high - 0.04f, high - 0.012f); Fine(() => { Small("s tour", V(-w * 0.22f, -0.02f, high - 0.0406f), V(1f, 0.1f, 0f), V(-0.1f, 1f, 0f), 0.24f); Small("s club", V(w * 0.2f, 0.03f, high - 0.0406f), V(1f, -0.05f, 0f), V(0.05f, 1f, 0f), 0.17f); }); });
    }

    /// <summary>A slab in the plane of a face, between two depths.</summary>
    void Plate2(float x0, float y0, float x1, float y1, float z0, float z1) => Block(x0, y0, z0, x1, y1, z1, 0.004f, Model.Side.All & ~Model.Side.Front);

    /// <summary>A pressed dish let into a board, so that nothing stands out: its hole (left, bottom, right, top).</summary>
    void Dish(Vector4 o, float deep, float rim = 0.013f)
    {
        On(Mat.Steel, Plated); if (Rough) { Block(o.X - rim, o.Y - rim, -0.002f, o.Z + rim, o.W + rim, 0f, 0f, Model.Side.Back); On(Mat.Paint, Rgb(70, 73, 78)); Block(o.X, o.Y, -0.003f, o.Z, o.W, -0.002f, 0f, Model.Side.Back); return; }
        const float t = 0.0016f; Board(o.X - rim, o.Y - rim, o.Z + rim, o.W + rim, -t, o); Block(o.X - rim, o.Y - rim, -t, o.Z + rim, o.W + rim, 0f, 0f, Model.Side.Left | Model.Side.Right | Model.Side.Top | Model.Side.Bottom); On(Mat.Steel, Rgb(140, 145, 152, 0.8f)); Hollow(o.X, o.Y, o.Z, o.W, -t, deep); Fine(() => { On(Mat.Steel, Plated); foreach (float x in new[] { o.X - rim / 2f, o.Z + rim / 2f }) foreach (float y in new[] { o.Y - rim / 2f + 0.002f, o.W + rim / 2f - 0.002f }) Screw(x, y, -t, -Z, 0.0034f, 7); });
    }

    /// <summary>The latch that pulls the lid down when one turns its wings.</summary>
    void Butterfly(float x, float y, float deep, float top)
    {
        On(Mat.Steel, Chrome); Cut(Rounded(0.062f, 0.021f, 0.0104f, 5), P(x, y - 0.004f, 0f), D(X), D(Y), -D(Z), -0.0085f, -0.0045f, 0.0012f, false, true); if (Rough) return;
        Fine(() => { On(Mat.Steel, Plated); Turned(V(x, y - 0.004f, deep), -Z, 20, V(0.0165f, 0f), V(0.0165f, 0.0025f), V(0.0145f, 0.004f), V(0.0135f, 0.0095f), V(0.012f, 0.011f), V(0f, 0.011f)); Block(x - 0.0125f, y + 0.006f, -0.0045f, x + 0.0125f, top + 0.03f, -0.0029f, 0.0005f); Block(x - 0.0125f, top + 0.024f, -0.0045f, x + 0.0125f, top + 0.03f, 0.007f, 0.0005f); Block(x - 0.0125f, y + 0.006f, -0.0045f, x + 0.0125f, y + 0.009f, 0.008f, 0.0005f); On(Mat.Steel, Chrome); Screw(x, y - 0.004f, 0.0018f, -Z, 0.0055f, 12); });
    }

    /// <summary>A handle with a rubber grip, held down by a spring.</summary>
    void Handle(float x, float y, float deep)
    {
        On(Mat.Rubber, Coal); Bar(V(x - 0.046f, y - 0.03f, 0.001f), V(x + 0.046f, y - 0.03f, 0.001f), 0.0098f, 14); if (Rough) return;
        On(Mat.Steel, Chrome); foreach (int s in new[] { -1, 1 }) Pipe(0.0042f, 8, false, V(x + s * 0.062f, y + 0.036f, 0.007f), V(x + s * 0.062f, y - 0.018f, 0.0025f), V(x + s * 0.0585f, y - 0.0275f, 0.0012f), V(x + s * 0.045f, y - 0.03f, 0.001f)); Fine(() => { On(Mat.Steel, Plated); Bar(V(x - 0.072f, y + 0.038f, 0.007f), V(x + 0.072f, y + 0.038f, 0.007f), 0.0052f, 10); Coil(0.0072f, 0.0011f, 9, V(x - 0.03f, y + 0.038f, 0.007f), V(x, y + 0.038f, 0.007f), V(x + 0.03f, y + 0.038f, 0.007f)); On(Mat.Rubber, Rgb(12, 12, 14)); foreach (int k in new[] { -2, -1, 0, 1, 2 }) Turned(V(x + k * 0.016f - 0.0012f, y - 0.03f, 0.001f), X, 14, V(0.0097f, 0f), V(0.0106f, 0.0004f), V(0.0106f, 0.002f), V(0.0097f, 0.0024f)); });
    }

    void Stickers(int side, float wide, float high, int seed)
    {
        void On_(string name, float x, float y, float w, float turn) { float a = turn * MathF.PI / 180f; Small(name, V(x, y, -0.0006f), V(MathF.Cos(a), MathF.Sin(a), 0f), V(-MathF.Sin(a), MathF.Cos(a), 0f), w); } float r = R(seed * 7 + side, 14);
        if (side == 0) { On_("s code", 0.3f * wide, high * 0.3f, 0.15f, 4f * (r - 0.5f)); if (r > 0.35f) On_("s fragile", 0.3f * wide - 0.02f, high * 0.3f + 0.105f, 0.13f, -6f + 12f * r); if (r < 0.6f) On_("s hurry", -0.31f * wide, high * 0.36f + 0.1f, 0.12f, 7f); }
        else if (side == 1) { On_("s up", -0.28f * wide, high * 0.4f, 0.1f, 2f); if (r > 0.5f) On_("tested", 0.3f * wide, high * 0.35f, 0.07f, -9f); }
        else if (side == 2) { On_("s tour", 0.24f * wide, high * 0.45f, 0.2f, -5f + 8f * r); On_("s club", -0.26f * wide, high * 0.71f, 0.13f, 2f); } else { On_(r > 0.5f ? "s slide" : "s knees", 0.27f * wide, high * 0.32f, 0.13f, 3f); if (r < 0.7f) On_("s code", -0.27f * wide, high * 0.38f, 0.12f, -2f); }
    }

    /// <summary>Foam with a hole for each thing, seen when the lid is up.</summary>
    void Packed(float w, float d, float line) => In(Tip(90f) * Move(0f, line - 0.05f, 0f), () =>
    {
        const float ply = 0.0115f; float x1 = w / 2f - ply, y1 = d / 2f - ply; var holes = new List<Vector4>(); float step = (2f * x1 - 0.06f) / 6f; for (int k = 0; k < 6; k++) { float x = -x1 + 0.03f + step * (k + 0.5f); holes.Add(new(x - 0.036f, -y1 + 0.05f, x + 0.036f, -y1 + 0.31f)); } Vector4 big = new(-x1 + 0.06f, -0.0f + 0.03f, -x1 + 0.06f + 0.42f, y1 - 0.05f), other = new(big.Z + 0.06f, big.Y, x1 - 0.06f, y1 - 0.05f); holes.Add(big); holes.Add(other); On(Mat.Rubber, Rgb(52, 54, 60)); Board(-x1, -y1, x1, y1, 0f, Rough ? [] : holes.ToArray()); if (Rough) return;
        On(Mat.Rubber, Rgb(38, 40, 45)); foreach (var o in holes) Hollow(o.X, o.Y, o.Z, o.W, 0f, 0.075f); for (int k = 0; k < 6; k++) { if (k == 4) continue; var o = holes[k]; In(Move((o.X + o.Z) / 2f, o.Y + 0.035f, 0.045f), () => Radio2()); }
        // In the big ones: two headsets, and tape in all colours
        In(Tip(-90f) * Move((big.X + big.Z) / 2f - 0.09f, (big.Y + big.W) / 2f - 0.02f, 0.072f), () => Headset(Royal, false)); In(Tip(-90f) * Move((big.X + big.Z) / 2f + 0.11f, (big.Y + big.W) / 2f - 0.03f, 0.072f), () => Headset(Crimson, false)); Vector4[] tape = [Yellow, Crimson, Snowy, Royal, Coal, Moss]; for (int k = 0; k < 6; k++) { float x = other.X + 0.065f + (k % 3) * 0.118f, y = other.Y + 0.062f + (k / 3) * 0.115f; if (x > other.Z - 0.05f || y > other.W - 0.05f) continue; var c = tape[k]; In(Tip(-90f) * Move(x, y, 0.074f), () => Tape(c, 0.052f, k % 2 == 0 ? 0.05f : 0.026f)); }
    });

    /// <summary>A radio on its back in foam.</summary>
    void Radio2() { On(Mat.Paint, Coal); Panel(0f, 0.058f, 0.056f, 0.116f, 0.008f, -0.017f, 0.017f, 0.005f); Front("radio", 0f, 0.058f, -0.0172f, 0.049f); On(Mat.Rubber, Coal); Turned(-0.016f, 0.114f, 0f, 12, V(0.008f, 0f), V(0.008f, 0.012f), V(0.0062f, 0.018f), V(0.005f, 0.105f), V(0f, 0.107f)); Ridged(V(0.0145f, 0.115f, 0f), Y, 0.0075f, 0.011f, 14, 0.0008f); }

    /// <summary>A wheel that turns every way, at (x, z) under something 0.142 k above the floor. With a brake one can step on.</summary>
    void Castor(float x, float z, float turn, bool brake, float k = 1f, Vector4? tyre = null) => In(Move(x, 0f, z), () =>
    {
        On(Mat.Steel, Plated); Plate(0f, 0f, 0.1f * k, 0.086f * k, 0.008f * k, 0.138f * k, 0.1418f * k, 0.0008f);
        In(Turn(turn), () =>
        {
            On(Mat.Steel, Plated); Turned(0f, 0.1165f * k, 0f, 15, Soft(0.002f, V(0f, 0f), V(0.03f * k, 0f), V(0.034f * k, 0.008f * k), V(0.034f * k, 0.014f * k), V(0.028f * k, 0.0218f * k), V(0f, 0.0218f * k))); Block(-0.026f * k, 0.109f * k, -0.024f * k, 0.026f * k, 0.1175f * k, 0.041f * k, 0.002f);
            foreach (int s in new[] { -1, 1 }) Cut([V(-0.024f * k, 0.116f * k), V(0.041f * k, 0.116f * k), V(0.047f * k, 0.054f * k), V(0.037f * k, 0.037f * k), V(0.019f * k, 0.037f * k), V(0.007f * k, 0.054f * k)], P(0f, 0f, 0f), D(Z), D(Y), D(X), s * 0.0245f * k - 0.0014f * k, s * 0.0245f * k + 0.0014f * k, 0.0006f, true, true);
            On(Mat.Rubber, tyre ?? Rgb(36, 82, 190, 0.8f)); Turned(V(-0.0185f * k, 0.05f * k, 0.028f * k), X, 20, Soft(0.005f * k, V(0.036f * k, 0f), V(0.05f * k, 0f), V(0.05f * k, 0.037f * k), V(0.036f * k, 0.037f * k))); On(Mat.Paint, Rgb(206, 210, 216, 0.8f)); foreach (int s in new[] { -1, 1 }) Turned(V(s * 0.0185f * k, 0.05f * k, 0.028f * k), X * s, 14, V(0.0365f * k, 0f), V(0.0365f * k, 0f), V(0.033f * k, -0.003f * k), V(0.016f * k, -0.003f * k), V(0.014f * k, 0.002f * k), V(0f, 0.002f * k));
            On(Mat.Steel, Chrome); Bar(V(-0.033f * k, 0.05f * k, 0.028f * k), V(0.033f * k, 0.05f * k, 0.028f * k), 0.0062f * k, 6); if (!brake) return; On(Mat.Paint, Rgb(186, 30, 34)); Cut([V(0.036f * k, 0.1f * k), V(0.082f * k, 0.088f * k), V(0.1f * k, 0.093f * k), V(0.1f * k, 0.099f * k), V(0.08f * k, 0.097f * k), V(0.036f * k, 0.107f * k)], P(0f, 0f, 0f), D(Z), D(Y), D(X), -0.021f * k, 0.021f * k, 0.0012f, true, true);
        });
    });
}
