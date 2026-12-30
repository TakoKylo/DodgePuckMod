using System.Numerics;
using static Model;

/// <summary>
/// The bleachers: varnished boards on steel frames with wheels, made to be pushed together against the wall. They stand exactly
/// where the arena's stand, for its crowd sits on them: on the front edge of a step, with the feet on the step below.
/// In here x goes along the stand, y up from the floor, z from the front edge (28 from the middle of the hall) to the wall.
/// </summary>
sealed partial class Hall
{
    const float Booth = 12.72f, SeatsHalf = 5.36f, Pace = 0.7295f, StandEnd = 31.8f, StandDeep = 5.05f;
    static readonly Vector4 Pine = Rgb(204, 158, 104, 1.1f), PineDark = Rgb(120, 88, 56, 0.4f), Under_ = Rgb(62, 68, 80, 0.8f), RiserBlue = Rgb(44, 64, 122, 0.9f), RiserRed = Rgb(140, 40, 42, 0.9f), RiserGrey = Rgb(70, 76, 88, 0.8f), Nosing = Rgb(232, 178, 40, 1.2f);
    /// <summary>How high the deck of a row lies.</summary>
    static float Tread(int r) => 0.4875f + 0.5f * r;

    void Bleachers()
    {
        foreach (int s in Two)
        {
            string at = s > 0 ? "east" : "west"; for (int b = -2; b <= 2; b++) { int block = b; In(Stand(new(s * 28f, 0f, b * Booth), X * s), () => BleacherBlock(s, block, $"bleacher {at} {block + 3}")); }
            for (int b = -3; b <= 2; b++) { float z0 = b == -3 ? -StandEnd : b * Booth + SeatsHalf, z1 = b == 2 ? StandEnd : (b + 1) * Booth - SeatsHalf; int k = b; In(Stand(new(s * 28f, 0f, (z0 + z1) / 2f), X * s), () => BleacherAisle((z1 - z0) / 2f, k == -3 ? s : k == 2 ? -s : 0, $"aisle {at} {k + 4}")); }
            In(Stand(new(s * 28f, 0f, 0f), X * s), () =>
            {
                // A rail behind the last row
                m.Split = 1.4f; On(Mat.Paint, Under_); foreach (var (y, r) in new[] { (2.26f, 0.014f), (2.62f, 0.014f), (3.02f, 0.024f) }) Bar(V(-StandEnd + 0.02f, y, 4.95f), V(StandEnd - 0.02f, y, 4.95f), r, 10); for (int k = 0; k <= 36; k++) { float x = -StandEnd + 0.06f + k * (2f * StandEnd - 0.12f) / 36f; Bar(V(x, Tread(3), 4.95f), V(x, 3.02f, 4.95f), 0.02f, 8, false); }
                // The back, and its inside: that gets light at the open ends only, so these are pieces of their own
                On(Mat.Paint, RiserGrey); void Back(float a, float b, float z, Vector3 to, float split) { m.Split = split; m.Flat(P(a, 0.1f, z), P(b, 0.1f, z), P(b, Tread(3) - 0.004f, z), P(a, Tread(3) - 0.004f, z), D(to)); }
                Back(-StandEnd, StandEnd, StandDeep, Z, 3f); Back(3f - StandEnd, StandEnd - 3f, StandDeep - 0.012f, -Z, 3f); foreach (int e in Two) Back(e * (StandEnd - 3f), e * StandEnd, StandDeep - 0.012f, -Z, 0.5f);
                foreach (int e in Two) Group($"under {at} {(e > 0 ? 2 : 1)}", P(e * 29.6f, 0.3f, 2.2f), () => Twice(() => UnderThere(e, (s + 1) * 2 + e)));
                // Flags along it, for either side
                foreach (float x in new[] { -27.2f, -15.4f, -4.2f, 6.1f, 16.3f, 25.6f }) { float world = -s * x; var team = world > 0f ? Rgb(34, 72, 176) : Rgb(182, 34, 38); In(Move(x, Tread(3), 4.912f), () => Group($"flag {at} {(int)MathF.Round(x)}", P(0f, 1.6f, 0f), () => Twice(() => Flag(team, (int)MathF.Abs(x) + s, true)))); }
            });
        }
    }

    void BleacherBlock(int s, int b, string name)
    {
        const float h = SeatsHalf; for (int r = 0; r < 4; r++)
        {
            float y = Tread(r), back = r == 3 ? StandDeep : r + 1.036f, foot = r == 0 ? 0.07f : y - 0.5f; m.Split = 1.4f; On(Mat.Timber, Vary(Pine, b * 4 + r + 20, s + 3, 0.05f)); Clad("bleacher deck", P(-h, y, r), D(X) * (2f * h), D(Z) * (back - r), 9f);
            foreach (var (x0, x1) in b == 0 ? new[] { (-h, 0f), (0f, h) } : new[] { (-h, h) }) { On(Mat.Paint, b * Booth - s * (x0 + x1) / 2f > 0f ? RiserBlue : RiserRed); Clad("bleacher riser", P(x0, foot, r + 0.036f), D(X) * (x1 - x0), D(Y) * (y - 0.045f - foot), 7f); }
            On(Mat.Paint, Under_); Block(-h, y - 0.05f, r - 0.004f, h, y - 0.001f, r + 0.036f, 0.004f);
            // From below and from behind
            On(Mat.Wood, PineDark); m.Split = 2.7f; m.Flat(P(-h, y - 0.03f, r + 0.036f), P(h, y - 0.03f, r + 0.036f), P(h, y - 0.03f, back), P(-h, y - 0.03f, back), -Y); m.Flat(P(-h, foot, r + 0.05f), P(h, foot, r + 0.05f), P(h, y - 0.03f, r + 0.05f), P(-h, y - 0.03f, r + 0.05f), D(Z)); m.Flat(P(-h, foot, r + 0.036f), P(h, foot, r + 0.036f), P(h, foot, r + 0.05f), P(-h, foot, r + 0.05f), -Y);
        }
        m.Split = 0f; Group(name, P(0f, 1.3f, 2f), () =>
        {
            Twice(() =>
            {
                for (int r = 0; r < 4; r++) for (int k = 0; k < 4; k++)
                {
                    float y = Tread(r), x0 = -h + k * h / 2f + 0.003f, x1 = x0 + h / 2f - 0.006f; int seed = (s + 1) * 100 + (b + 2) * 16 + r * 4 + k; var tone = Vary(Lacquer, seed, 1, 0.07f); m.Split = 1.4f; if (Rough) { On(Mat.Wood, tone); Block(x0, y + 0.017f, r - 0.03f, x1, y + 0.055f, r + 0.286f); continue; }
                    for (int q = 0; q < 3; q++) { On(Mat.Wood, Vary(tone, seed, q + 5, 0.06f)); float z = r - 0.03f + q * 0.108f; Block(x0, y + 0.017f, z, x1, y + 0.055f, z + 0.1f, q == 0 ? 0.013f : 0.006f); }
                }
                m.Split = 0f; On(Mat.Paint, Under_); for (int r = 0; r < 4; r++) foreach (int e in Two) Block(e * (h - 0.001f) - 0.004f, Tread(r) + 0.004f, r - 0.026f, e * (h - 0.001f) + 0.004f, Tread(r) + 0.05f, r + 0.282f);
                if (Math.Abs(b) == 2) foreach (float x in new[] { -h + 0.12f, 0f, h - 0.12f }) BleacherFrame(x, 0f);
            });
            Fine(() =>
            {
                if (Math.Abs(b) == 2) foreach (float x in new[] { -h / 2f, h / 2f }) BleacherFrame(x, 0f); else foreach (float x in new[] { -h + 0.12f, 0f, h - 0.12f }) BleacherFrame(x, 0f);
                // Where one sheet of the decks and of what closes the steps ends: a strip over the joint, screwed down
                for (int r = 0; r < 4; r++) for (int k = 0; k <= 5; k++)
                {
                    float y = Tread(r), back = r == 3 ? StandDeep - 0.03f : r + 1.03f, foot = r == 0 ? 0.075f : y - 0.497f, x = -h + k * h / 2.5f; bool edge = k is 0 or 5; x = Math.Clamp(x, -h + 0.02f, h - 0.02f); m.Split = 0.5f;
                    On(Mat.Steel, Alu); Block(x - 0.018f, y + 0.0004f, r + 0.29f, x + 0.018f, y + 0.0035f, back, 0.0012f, Side.All & ~Side.Bottom); if (!edge) Block(x - 0.014f, foot, r + 0.0325f, x + 0.014f, y - 0.052f, r + 0.0358f, 0.0012f);
                    m.Split = 0f; On(Mat.Steel, Iron); for (int q = 0; q < 5; q++) Screw(x + (q % 2 == 0 ? -0.008f : 0.008f), y + 0.0035f, r + 0.33f + q * (back - r - 0.37f) / 4f, Y, 0.0048f, 6); if (edge) continue;
                    foreach (float up in new[] { foot + 0.03f, y - 0.09f }) Screw(x, up, r + 0.0325f, -Z, 0.0048f, 6); for (int q = 1; q < 4; q++) foreach (float up in new[] { foot + 0.025f, y - 0.075f }) Screw(x + q * h / 10f, up, r + 0.036f, -Z, 0.0045f, 6);
                }
                for (int r = 0; r < 4; r++)
                {
                    // What the boards are screwed to, the numbers of the places, and of the row for whoever comes up the steps
                    float y = Tread(r); for (int k = 0; k < 9; k++) { float x = Math.Clamp(-h + k * h / 4f, -h + 0.05f, h - 0.05f); On(Mat.Paint, Under_); Block(x - 0.025f, y, r + 0.0f, x + 0.025f, y + 0.017f, r + 0.27f, 0.002f); On(Mat.Steel, Plated); foreach (float e in k is 0 or 8 ? new[] { 0f } : new[] { -0.022f, 0.022f }) for (int q = 0; q < 3; q++) Screw(x + e, y + 0.0548f, r + 0.02f + q * 0.108f, Y, 0.0062f, 8); }
                    for (int k = 0; k < 15; k++) Number(s > 0 ? 15 - k : k + 1, V((k - 7) * Pace, y + 0.0556f, r + 0.236f), X, Z, 0.046f); int row = r; foreach (int e in Two) In(Move(e * (h - 0.16f), y - 0.16f, r + 0.036f), () => { On(Mat.Paint, White); Panel(0f, 0f, 0.15f, 0.1f, 0.01f, -0.004f, -0.0004f, 0.0008f, false); Number(row + 1, V(0f, 0f, -0.0045f), X, Y, 0.12f); On(Mat.Steel, Plated); foreach (int q in Two) Screw(q * 0.066f, 0f, -0.004f, -Z, 0.0045f); });
                }
                LeftBehind(s, b);
            });
        });
    }

    /// <summary>A frame of the steel below: a post, an arm and a rail on wheels for every row. off: how much further back than the rows it stands.</summary>
    void BleacherFrame(float x, float off)
    {
        for (int r = 0; r < 4; r++)
        {
            float y = Tread(r) - 0.052f, z = r + 0.12f + off, back = r == 3 ? StandDeep - 0.1f : r + 0.98f + off; On(Mat.Paint, Under_); Block(x - 0.025f, 0.1f, z - 0.025f, x + 0.025f, y, z + 0.025f, 0f, Side.All & ~(Side.Top | Side.Bottom)); Block(x - 0.02f, y - 0.05f, r + 0.05f + off, x + 0.02f, y, back, 0f); Block(x - 0.02f, 0.085f, z - 0.05f, x + 0.02f, 0.135f, back, 0f); Strip(V(x, 0.14f, back - 0.06f), V(x, y - 0.05f, z + 0.03f), 0.03f, 0.02f); if (r == 3) Block(x - 0.025f, 0.1f, StandDeep - 0.14f, x + 0.025f, y, StandDeep - 0.09f, 0f, Side.All & ~(Side.Top | Side.Bottom));
            foreach (float at in new[] { z + 0.02f, back - 0.1f }) { On(Mat.Rubber, Coal); Turned(V(x + 0.024f, 0.055f, at), X, 14, V(0f, 0f), V(0.055f, 0f), V(0.055f, 0f), V(0.055f, 0.036f), V(0.055f, 0.036f), V(0f, 0.036f)); Fine(() => { On(Mat.Steel, Plated); Turned(V(x + 0.06f, 0.055f, at), X, 6, V(0.012f, 0f), V(0.012f, 0f), V(0.012f, 0.008f), V(0f, 0.0085f)); }); }
        }
    }

    /// <summary>The way up between two blocks, or beside the last one. outer: on which side there is nothing more.</summary>
    void BleacherAisle(float half, int outer, string name)
    {
        for (int r = 0; r < 4; r++)
        {
            float y = Tread(r), z0 = r + 0.5f, z1 = r == 3 ? StandDeep : r + 1.5f, foot = r == 0 ? 0.07f : y - 0.5f, side = r == 0 ? 0.02f : y - 0.5f; m.Split = 1.4f; On(Mat.Timber, Vary(Pine, r + 50, 4, 0.05f)); Clad("bleacher aisle", P(-half, y, z0), D(X) * (2f * half), D(Z) * (z1 - z0), 9f); On(Mat.Paint, RiserGrey); Clad("aisle riser", P(-half, foot, z0), D(X) * (2f * half), D(Y) * (y - foot), 7f);
            foreach (int e in Two) if (e != outer) m.Flat(P(e * half, side, r + 0.036f), P(e * half, side, r + 0.5f), P(e * half, y, r + 0.5f), P(e * half, y, r + 0.036f), D(X) * -e); On(Mat.Paint, Nosing); Block(-half, y - 0.035f, z0 - 0.012f, half, y + 0.003f, z0 + 0.034f, 0.003f);
            On(Mat.Wood, PineDark); m.Split = 2.7f; m.Flat(P(-half, y - 0.03f, z0), P(half, y - 0.03f, z0), P(half, y - 0.03f, z1), P(-half, y - 0.03f, z1), -Y); m.Flat(P(-half, foot, z0 + 0.014f), P(half, foot, z0 + 0.014f), P(half, y - 0.03f, z0 + 0.014f), P(-half, y - 0.03f, z0 + 0.014f), D(Z)); if (outer != 0) m.Flat(P(outer * half, foot, z0), P(outer * half, foot, z0 + 0.014f), P(outer * half, y - 0.03f, z0 + 0.014f), P(outer * half, y - 0.03f, z0), D(X) * outer);
            if (outer != 0) { On(Mat.Paint, Under_); m.Split = 1.4f; Block(outer * half - 0.012f, y - 0.075f, z0, outer * half + 0.012f, y + 0.012f, z1, 0.003f); }
        }
        m.Split = 0f; float mid = outer * (half - 0.05f), wide = outer == 0 ? 0.66f : half - 0.09f, shift = outer * -0.02f; Vector3 T(float z, float lift) => V(mid, 0.2375f + z * 0.5f + lift, z); Group(name, P(0f, 1.4f, 2f), () => Twice(() =>
        {
            for (int r = 0; r < 4; r++) In(Move(shift, r == 0 ? 0f : Tread(r) - 0.5f, r), () => HalfStep(wide, r == 0 ? 0.2375f : 0.25f));
            // A rail to hold on to
            On(Mat.Paint, Under_); m.Split = 1.4f; Pipe(0.024f, 12, false, T(0.05f, 0.02f), T(0.05f, 0.80f), T(0.07f, 0.86f), T(0.13f, 0.885f), T(3.5f, 0.95f), V(mid, 2.915f, 4.3f), V(mid, 2.89f, 4.37f), V(mid, 2.83f, 4.4f), V(mid, 1.99f, 4.4f)); Bar(T(0.05f, 0.5f), T(3.6f, 0.55f), 0.016f, 8); foreach (float z in new[] { 1.25f, 2.25f, 3.25f }) Bar(V(mid, 0.2375f + 0.25f * MathF.Floor(z * 2f) + (outer != 0 ? -0.25f : 0f), z), T(z, 0.92f), 0.02f, 8, false); m.Split = 0f;
            Fine(() => { foreach (float z in new[] { 0.05f, 1.25f, 2.25f, 3.25f, 4.4f }) { float y = MathF.Min(1.9875f, 0.2375f + 0.25f * MathF.Floor(z * 2f + 0.001f) - (outer != 0 && z > 0.1f && z < 4f ? 0.25f : 0f)); if (z < 0.1f) y = outer == 0 ? 0.2375f : 0f; On(Mat.Paint, Under_); Turned(V(mid, y, z), Y, 14, V(0.054f, 0f), V(0.054f, 0.007f), V(0.032f, 0.009f), V(0.029f, 0.034f), V(0.02f, 0.036f)); On(Mat.Steel, Plated); for (int k = 0; k < 3; k++) { float a = k * MathF.Tau / 3f + 0.5f; Turned(V(mid + MathF.Cos(a) * 0.043f, y + 0.0072f, z + MathF.Sin(a) * 0.043f), Y, 6, V(0.007f, 0f), V(0.007f, 0f), V(0.007f, 0.0055f), V(0f, 0.006f)); } } });
            if (outer == 0) return;
            // At the end of the stand: bars, so that nobody falls out of it, and the frame that carries it
            float edge = outer * (half - 0.012f); On(Mat.Paint, Under_); foreach (float lift in new[] { 0.2f, 0.98f }) { Bar(V(edge, Tread(0) - 0.25f + lift, 0.3f), V(edge, Tread(3) + lift, 3.6f), 0.014f, 8); Bar(V(edge, Tread(3) + lift, 3.6f), V(edge, Tread(3) + lift, 4.95f), 0.014f, 8); } int bars = Rough ? 12 : 36; for (int k = 0; k <= bars; k++) { float z = 0.3f + 4.62f * k / bars, y = z < 3.6f ? Tread(0) - 0.25f + (z - 0.3f) * (Tread(3) - Tread(0) + 0.25f) / 3.3f : Tread(3); Bar(V(edge, y + 0.2f, z), V(edge, y + 0.98f, z), Rough ? 0.011f : 0.008f, 6, false); } foreach (float z in new[] { 0.6f, 1.6f, 2.6f, 3.6f, 4.9f }) { float y = Tread(Math.Min(3, (int)(z - 0.5f))); Bar(V(edge, y - 0.05f, z), V(edge, y + 1.0f, z), 0.02f, 8, false); }
            BleacherFrame(outer * (half - 0.08f), 0.5f); BleacherFrame(-outer * (half - 0.06f), 0.5f);
        }));
    }

    /// <summary>Half as high as a row, w to either side: something soft on top, a yellow edge.</summary>
    void HalfStep(float w, float high)
    {
        m.Split = 0.14f; On(Mat.Paint, RiserGrey); Block(-w + 0.015f, 0.004f, 0.015f, w - 0.015f, high - 0.035f, 0.498f, 0f, Side.All & ~(Side.Bottom | Side.Front | Side.Top)); m.Split = 0.7f; On(Mat.Wood, Lacquer); Block(-w, high - 0.035f, 0f, w, high, 0.498f, 0.006f); m.Split = 0f; On(Mat.Paint, Nosing); Block(-w - 0.003f, high - 0.032f, -0.012f, w + 0.003f, high + 0.003f, 0.034f, 0.004f);
        Fine(() => { On(Mat.Rubber, Rgb(44, 47, 54)); for (int k = 0; k < 3; k++) Block(-w + 0.05f, high, 0.09f + k * 0.13f, w - 0.05f, high + 0.0035f, 0.17f + k * 0.13f, 0.0012f); On(Mat.Steel, Plated); foreach (int e in Two) foreach (float z in new[] { 0.07f, 0.46f }) Screw(e * (w - 0.026f), high, z, Y, 0.006f, 8); });
    }

    /// <summary>What people have put down between the rows.</summary>
    void LeftBehind(int s, int b)
    {
        int own = (s + 2) * 77 + (b + 2) * 13; for (int k = 0; k < 14; k++)
        {
            int seed = own * 31 + k, r = k % 4; int kind = (k * 5 + own) % 12; bool along = kind is 6 or 9; float x = (k - 6.5f) * 0.75f + 0.3f * (R(seed, 2) - 0.5f), z = r + (along ? 0.66f : 0.62f + 0.24f * R(seed, 1)); bool blue = b * Booth - s * x > 0f; var team = blue ? Rgb(34, 72, 176) : Rgb(182, 34, 38);
            In(Turn(along ? 70f + 40f * R(seed, 3) : 360f * R(seed, 3)) * Move(x, Tread(r), z), () =>
            {
                switch (kind)
                {
                    case 0: PaperCup(true); break;
                    case 1: CupLying(false); In(Move(0.11f, 0f, 0.05f), () => Lids(1)); break;
                    case 2: Can(k % 2 == 0 ? "can" : "can b"); In(Move(0.09f, 0f, 0.03f), () => Can("can b")); break;
                    case 3: In(Tip(90f) * Move(0f, 0.0329f, -0.1f), () => WaterBottle(-0.1f)); break;
                    case 4: Carton(true, seed); break;
                    case 5: Programmes(1, seed); break;
                    case 6: FoamHandLying(team); break;
                    case 7: SportsBottle(team, "s club"); break;
                    case 8: Crumpled(V(0f, 0.026f, 0f), 0.028f, seed, Rgb(236, 234, 226, 0.8f)); Crumpled(V(0.12f, 0.021f, 0.05f), 0.022f, seed + 1, Rgb(214, 190, 150, 0.8f)); break;
                    case 9: In(Tip(90.9f) * Move(0f, 0.0191f, 0f), () => Glove(team)); In(Tip(90.9f) * Turn(140f) * Move(0.16f, 0.0191f, 0.05f), () => Glove(team)); break;
                    case 10: In(Turn(50f), () => CartonLying(seed)); for (int q = 0; q < 9; q++) { On(Mat.Paint, Rgb(252, 240, 206, 0.6f)); m.Ball(P(0.12f + 0.16f * R(seed, q + 20), 0.009f, 0.2f * (R(seed, q + 30) - 0.5f)), 0.009f, 6, 4); } break;
                    default: Doughnut(Rgb(236, 120, 160, 1.2f), true); break;
                }
            });
        }
        // Along the rail at the back there is room for what is bigger
        In(Turn(-12f) * Move(-3.6f + 1.4f * R(own, 9), Tread(3), 4.55f), () => Rucksack(Vary(R(own, 10) < 0.5f ? Rgb(206, 120, 30) : Rgb(36, 118, 92), own, 11, 0.2f), own)); float spot = 2.2f + 1.6f * R(own, 12); if (own % 3 == 2) { /* chairs lean between two posts */ float step = (2f * StandEnd - 0.12f) / 36f, first = 0.06f - StandEnd + s * b * Booth; spot = first + (MathF.Floor((spot - first) / step) + 0.5f) * step; } In(Turn(8f) * Move(spot, Tread(3), 4.5f), () => { if (own % 3 == 0) SportsBag(Rgb(64, 68, 76), false, own); else if (own % 3 == 1) { Rucksack(Rgb(60, 78, 150), own + 1); In(Turn(30f) * Move(0.5f, 0f, 0f), () => PaperCup(true)); } else In(Turn(-8f), FoldedChairs); });
    }

    /// <summary>The first one leans on the middle rail, the others on each other.</summary>
    void FoldedChairs() { for (int k = 0; k < 3; k++) { int n = k; In(Tip(10.1f) * Move(0.02f * n, 0f, 0.3f - 0.0433f * n), () => FoldedChair(Rgb(44, 48, 56))); } }

    /// <summary>What has rolled under there, seen from the end of the stand. Nobody ever moves the bleachers to look.</summary>
    void UnderThere(int e, int seed)
    {
        void Lay(float x, float z, Action what) => In(Turn(360f * R(seed * 9 + (int)(x * 7f), 4)) * Move(e * x, 0.012f, z), what);
        Lay(30.3f, 2.1f, () => Loose(Ball.Kind.Dodge, 0f, 0f, 0f, seed)); Lay(29.4f, 3.3f, () => Loose(seed % 2 == 0 ? Ball.Kind.Volley : Ball.Kind.Basket, 0f, 0f, 0f, seed + 1)); Lay(27.75f, 2.6f, () => Loose(Ball.Kind.Dodge, 0f, 0f, 0f, seed + 2)); Lay(28.8f, 4.3f, () => Loose(Ball.Kind.Blue, 0f, 0f, 0f, seed + 3));
        Lay(31.3f, 3.1f, () => CupLying(true)); Lay(31.1f, 1.4f, () => CartonLying(seed)); Lay(30.0f, 4.4f, () => Sneaker(Rgb(52, 60, 74), Snowy, 1)); Lay(31.0f, 3.9f, () => { Crumpled(V(0f, 0.03f, 0f), 0.034f, seed, Snowy); Crumpled(V(0.3f, 0.025f, 0.1f), 0.028f, seed + 1, Rgb(230, 190, 60)); }); Lay(29.9f, 2.9f, () => Programmes(1, seed)); Lay(30.9f, 2.5f, ShuttleLying); if (seed % 3 == 0) Lay(30.4f, 3.7f, () => Duck(0.12f, DuckYellow, Bill)); Lay(31.25f, 4.6f, () => FoamHandLying(e > 0 ? Rgb(182, 34, 38) : Rgb(34, 72, 176)));
    }
}
