using System.Numerics;

/// <summary>Television: a camera on its tripod.</summary>
sealed partial class Hall
{
    // ---- the platform ----

    /// <summary>A soft bag with a flap and a strap.</summary>
    void Satchel()
    {
        var c = Rgb(44, 48, 56); On(Mat.Cloth, c); Loft(Rounded(0.36f, 0.17f, 0.05f, 4), 7, t => { float soft = 1f - 0.12f * MathF.Pow(2f * t - 1f, 4f); return (V(0f, 0.27f * t, 0f), X * (soft * (1f - 0.05f * t)), Z * (soft * (1f - 0.16f * t))); }); On(Mat.Cloth, Rgb(56, 60, 70)); m.BothSides(() => m.Sheet(Rough ? 2 : 10, Rough ? 3 : 10, (u, v) => { float a = 2f * u - 1f, x = a * 0.172f; Vector2 q = v < 0.35f ? new(0.07f - 0.155f * v / 0.35f, 0.274f + 0.012f * MathF.Sin(v / 0.35f * MathF.PI)) : new(-0.086f - 0.006f * MathF.Sin((v - 0.35f) * 5f), 0.274f - (v - 0.35f) / 0.65f * 0.17f); return P(x, q.Y - 0.012f * a * a * a * a, q.X - 0.003f); }, new(0.36f, 0.33f))); Fine(() => { On(Mat.Cloth, Coal); foreach (int s in new[] { -1, 1 }) Block(s * 0.09f - 0.013f, 0.07f, -0.0985f, s * 0.09f + 0.013f, 0.26f, -0.0955f, 0.001f); On(Mat.Rubber, Coal); foreach (int s in new[] { -1, 1 }) Block(s * 0.09f - 0.018f, 0.11f, -0.106f, s * 0.09f + 0.018f, 0.145f, -0.097f, 0.004f); Front("press card", 0f, 0.19f, -0.0975f, 0.05f); });
        On(Mat.Cloth, Coal); Band(V(0.2f, 0f, 1f), 0.038f, 0.004f, false, Smooth(6, V(-0.175f, 0.22f, 0f), V(-0.23f, 0.24f, -0.03f), V(-0.27f, 0.08f, -0.12f), V(-0.2f, 0.006f, -0.2f), V(0f, 0.004f, -0.25f), V(0.2f, 0.006f, -0.2f), V(0.27f, 0.08f, -0.12f), V(0.23f, 0.24f, -0.03f), V(0.175f, 0.22f, 0f)));
    }

    // ---- what a camera stands on ----

    /// <summary>Three double legs and what keeps them apart.</summary>
    void Tripod(float high)
    {
        for (int k = 0; k < 3; k++)
        {
            float a = k * MathF.Tau / 3f + MathF.PI / 2f; var o = V(MathF.Cos(a), 0f, MathF.Sin(a)); var side = V(-o.Z, 0f, o.X); Vector3 top = o * 0.075f + V(0f, high - 0.02f, 0f), foot = o * 0.56f + V(0f, 0.035f, 0f); Vector3 At(float t) => Vector3.Lerp(top, foot, t); On(Mat.Paint, Rgb(30, 31, 35, 1.1f)); foreach (int e in new[] { -1, 1 }) Bar(top + side * (e * 0.034f), At(0.56f) + side * (e * 0.03f), 0.0135f, 10); On(Mat.Steel, Alu); foreach (int e in new[] { -1, 1 }) Bar(At(0.3f) + side * (e * 0.012f), At(0.93f) + side * (e * 0.009f), 0.0088f, 9); On(Mat.Paint, Rgb(38, 40, 45, 0.9f)); Strip(At(0.535f) - side * 0.052f, At(0.535f) + side * 0.052f, 0.05f, 0.05f, 0.008f); Strip(top - side * 0.056f, top + side * 0.056f, 0.042f, 0.05f, 0.008f); Strip(At(0.92f) - side * 0.032f, At(0.92f) + side * 0.032f, 0.036f, 0.044f, 0.007f); Bar(At(0.92f), At(1f), 0.011f, 9);
            On(Mat.Rubber, Coal); Turned(V(foot.X, 0f, foot.Z), Y, 18, Soft(0.006f, V(0f, 0f), V(0.043f, 0f), V(0.036f, 0.024f), V(0.018f, 0.04f), V(0f, 0.044f))); On(Mat.Steel, Rgb(120, 124, 130, 0.9f)); Strip(V(0f, 0.2f, 0f) + o * 0.03f, At(0.84f), 0.03f, 0.016f, 0.003f); Fine(() => { On(Mat.Paint, Crimson); Turned(At(0.535f) + side * 0.052f, side, 14, Soft(0.002f, V(0f, 0f), V(0.017f, 0f), V(0.015f, 0.02f), V(0f, 0.02f))); On(Mat.Rubber, Coal); Strip(V(0f, 0.2f, 0f) + o * 0.21f, V(0f, 0.2f, 0f) + o * 0.27f, 0.038f, 0.028f, 0.005f); });
        }
        On(Mat.Paint, Rgb(38, 40, 45, 0.9f)); Turned(0f, high - 0.055f, 0f, 28, V(0.05f, 0f), V(0.088f, 0.012f), V(0.094f, 0.03f), V(0.094f, 0.06f), V(0.086f, 0.068f), V(0.07f, 0.07f), V(0.0552f, 0.0712f)); Turned(0f, 0.185f, 0f, 18, Soft(0.004f, V(0f, 0f), V(0.042f, 0f), V(0.042f, 0.034f), V(0f, 0.034f)));
    }

    /// <summary>The part of the head that stays level, from the axis it tilts around down to the tripod.</summary>
    void FluidHead()
    {
        On(Mat.Paint, Rgb(30, 31, 35, 1.1f)); Turned(V(-0.08f, 0f, 0f), X, 30, Soft(0.005f, V(0f, 0f), V(0.056f, 0f), V(0.056f, 0.16f), V(0f, 0.16f))); Cut(Rounded(0.115f, 0.13f, 0.02f, 4), P(0f, -0.075f, 0f), D(X), D(Z), D(Y), -0.055f, 0.06f, 0.006f, true, true); Turned(0f, -0.165f, 0f, 30, V(0.045f, 0f), V(0.066f, 0.006f), V(0.07f, 0.012f), V(0.07f, 0.034f), V(0.062f, 0.04f)); On(Mat.Steel, Silver); Turned(0f, -0.2f, 0f, 26, V(0.044f, 0f), V(0.058f, 0.02f), V(0.0665f, 0.036f)); Fine(() =>
        {
            foreach (int s in new[] { -1, 1 }) { On(Mat.Rubber, Coal); Ridged(V(s * 0.08f, 0f, 0f), X * s, 0.047f, 0.018f, 26, 0.0022f); On(Mat.Paint, Snowy); for (int k = 0; k < 8; k++) { float a = k * MathF.Tau / 8f; Turned(V(s * 0.0982f, MathF.Cos(a) * 0.036f, MathF.Sin(a) * 0.036f), X * s, 6, V(0.0022f, 0f), V(0f, 0.0004f)); } On(Mat.Paint, Crimson with { W = 1.2f }); Turned(V(s * 0.098f, 0f, 0f), X * s, 16, V(0.015f, 0f), V(0.014f, 0.005f), V(0f, 0.006f)); }
            // A level, levers, the clamp below
            On(Mat.Steel, Silver); Turned(V(0f, -0.022f, -0.076f), Y, 16, V(0.0145f, 0f), V(0.0145f, 0.008f), V(0.0115f, 0.009f), V(0.0115f, 0.007f)); On(Mat.Paint, Rgb(150, 230, 60, 1.6f)); Turned(V(0f, -0.0155f, -0.076f), Y, 14, V(0.0115f, 0f), V(0f, 0.0006f)); On(Mat.Paint, Coal); Pipe(0.0045f, 7, false, V(-0.058f, -0.1f, -0.04f), V(-0.085f, -0.105f, -0.055f), V(-0.1f, -0.125f, -0.06f)); m.Ball(P(-0.103f, -0.13f, -0.061f), 0.0085f, 10, 7); On(Mat.Rubber, Coal); Ridged(V(0f, -0.3f, 0f), Y, 0.026f, 0.07f, 12, 0.003f); On(Mat.Steel, Silver); Bar(V(0f, -0.235f, 0f), V(0f, -0.2f, 0f), 0.009f, 10); Small("s club", V(-0.0578f, -0.075f, 0f), -Z, Y, 0.06f); Small("s club", V(0.0578f, -0.075f, 0f), Z, Y, 0.06f);
        });
    }

    /// <summary>The part that tilts: the plate, the camera, and the two bars one holds.</summary>
    void Tilted(int number)
    {
        On(Mat.Paint, Rgb(38, 40, 45, 0.9f)); Block(-0.052f, 0.052f, -0.2f, 0.052f, 0.07f, 0.17f, 0.004f); On(Mat.Steel, Silver); Block(-0.034f, 0.07f, -0.21f, 0.034f, 0.08f, 0.15f, 0.002f); In(Move(0f, 0.08f, 0f), () => TvCamera(number, true)); foreach (int s in new[] { -1, 1 })
        {
            On(Mat.Steel, Rgb(50, 52, 57, 1f)); Vector3 a = V(s * 0.085f, -0.01f, -0.045f), b = V(s * 0.25f, -0.14f, -0.6f), dir = Vector3.Normalize(b - a); Bar(a, b, 0.0095f, 10); On(Mat.Rubber, Coal); Turned(b - dir * 0.13f, dir, 14, V(0.0095f, 0f), V(0.0155f, 0.004f), V(0.0165f, 0.03f), V(0.0148f, 0.07f), V(0.0165f, 0.115f), V(0.0135f, 0.13f), V(0f, 0.132f)); On(Mat.Paint, Rgb(38, 40, 45, 0.9f)); Turned(a - dir * 0.012f, dir, 12, Soft(0.003f, V(0f, 0f), V(0.019f, 0f), V(0.019f, 0.036f), V(0f, 0.036f))); Fine(() =>
            {
                // Zoom under one thumb, focus under the other hand
                var at = b - dir * 0.18f; On(Mat.Paint, Coal); if (s > 0) { Strip(at - dir * 0.045f + V(0f, 0.018f, 0f), at + dir * 0.045f + V(0f, 0.018f, 0f), 0.045f, 0.04f, 0.008f); On(Mat.Paint, Rgb(120, 124, 130)); Strip(at + dir * 0.03f + V(-0.016f, 0.043f, 0f), at + dir * 0.03f + V(0.016f, 0.043f, 0f), 0.012f, 0.012f, 0.003f); Turned(at - dir * 0.02f + V(0f, 0.037f, 0f), V(0f, 1f, 0.2f), 10, V(0.006f, 0f), V(0.006f, 0.004f), V(0f, 0.005f)); } else { Turned(at + V(0f, 0.012f, 0f), V(-1f, 0f, 0f), 20, Soft(0.003f, V(0f, -0.02f), V(0.026f, -0.02f), V(0.026f, 0.02f), V(0f, 0.02f))); On(Mat.Rubber, Coal); Ridged(at + V(-0.02f, 0.012f, 0f), V(-1f, 0f, 0f), 0.03f, 0.02f, 20, 0.002f); }
                On(Mat.Rubber, Coal); var side = Vector3.Normalize(Vector3.Cross(dir, Y)); Cable(0.0032f, 5, at - dir * 0.045f, a + dir * 0.36f + side * 0.018f, a + dir * 0.24f - side * 0.017f + V(0f, 0.01f, 0f), a + dir * 0.1f + side * 0.016f, V(s * 0.07f, 0.03f, -0.1f), V(s * 0.06f, 0.12f, -0.17f));
            });
        }
        // What one hears with, over the left bar
        In(Turn(70f) * Roll(12f) * Move(-0.205f, -0.23f, -0.44f), () => Headset(Coal, true));
    }

    // ---- the camera ----

    /// <summary>A camera on its plate; it looks to +z. big: with a screen on top for whoever stands behind it.</summary>
    void TvCamera(int number, bool big)
    {
        var body = Rgb(46, 48, 53, 0.95f); const float mid = 0.122f; bool air = number == 1; On(Mat.Steel, Plated); Block(-0.046f, 0f, -0.15f, 0.046f, 0.016f, 0.14f, 0.003f); On(Mat.Paint, body); Cut(Rounded(0.15f, 0.208f, 0.022f, 4), P(0f, mid, 0f), D(X), D(Y), D(Z), -0.165f, 0.175f, 0.006f, true, true); On(Mat.Paint, Soot); Block(-0.079f, 0.034f, -0.14f, -0.074f, 0.206f, 0.128f, 0.002f); Small("cam side", V(-0.0793f, 0.12f, -0.006f), -Z, Y, 0.25f); Block(0.074f, 0.04f, -0.14f, 0.079f, 0.2f, 0.128f, 0.002f); Panel(0f, mid, 0.13f, 0.19f, 0.01f, -0.185f, -0.165f, 0.004f, false); On(Mat.Paint, Coal); Panel(0f, mid + 0.006f, 0.108f, 0.16f, 0.012f, -0.245f, -0.185f, 0.007f, false);
        Fine(() =>
        {
            In(Stand(V(0.079f, 0f, 0f), -X), () => { Slits(-0.12f, 0.07f, -0.05f, 0.17f, -0.0006f, 9, true); Small("cam " + number, V(0.05f, 0.125f, -0.0006f), X, Y, 0.082f); foreach (float x in new[] { -0.13f, 0.118f }) foreach (float y in new[] { 0.05f, 0.19f }) { On(Mat.Steel, Plated); Screw(x, y, 0f, -Z, 0.0035f); } }); for (int k = 0; k < 4; k++) Led(-0.024f + 0.016f * k, 0.188f, -0.245f, -Z, 0.0032f, k < 3 ? Rgb(60, 255, 120) : Rgb(60, 70, 64)); Front("s code", 0f, 0.1f, -0.2454f, 0.082f); foreach (float y in new[] { 0.05f, 0.07f }) { On(Mat.Steel, Chrome); Turned(V(0.052f, y, -0.185f), -Z, 12, V(0.008f, 0f), V(0.008f, 0.014f), V(0f, 0.014f)); }
            On(Mat.Rubber, Coal); Cable(0.0068f, 8, V(0.052f, 0.05f, -0.19f), V(0.054f, 0.045f, -0.235f), V(0.06f, -0.01f, -0.26f), V(0.075f, -0.1f, -0.2f), V(0.09f, -0.2f, -0.1f), V(0.12f, -0.3f, -0.02f)); Cable(0.0038f, 6, V(0.052f, 0.07f, -0.19f), V(0.056f, 0.085f, -0.24f), V(0.07f, 0.15f, -0.25f), V(0.05f, 0.25f, -0.2f), V(0.03f, 0.3f, -0.1f)); Front("sticky b", -0.03f, 0.055f, -0.2458f, 0.036f);
            // A microphone in its clip, wrapped in foam
            On(Mat.Paint, Coal); Block(0.055f, 0.24f, 0.045f, 0.09f, 0.29f, 0.075f, 0.005f); Block(0.02f, 0.245f, 0.05f, 0.056f, 0.26f, 0.07f, 0.002f); On(Mat.Steel, Rgb(70, 72, 78)); Bar(V(0.072f, 0.293f, -0.07f), V(0.072f, 0.293f, 0.1f), 0.0095f, 12); On(Mat.Cloth, Soot); Turned(V(0.072f, 0.293f, 0.08f), Z, 16, Soft(0.012f, V(0f, 0f), V(0.018f, 0f), V(0.0205f, 0.19f), V(0f, 0.195f))); On(Mat.Rubber, Coal); Cable(0.0026f, 5, V(0.072f, 0.293f, -0.07f), V(0.07f, 0.28f, -0.12f), V(0.045f, 0.24f, -0.15f), V(0.03f, 0.225f, -0.14f));
        });
        // The handle on top
        On(Mat.Paint, Soot); Pipe(0.0125f, 10, false, Smooth(4, V(0f, 0.22f, 0.13f), V(0f, 0.262f, 0.128f), V(0f, 0.28f, 0.105f), V(0f, 0.282f, 0f), V(0f, 0.28f, -0.075f), V(0f, 0.262f, -0.1f), V(0f, 0.22f, -0.102f))); On(Mat.Rubber, Coal); Bar(V(0f, 0.282f, 0.075f), V(0f, 0.282f, -0.05f), 0.0172f, 14);
        if (big)
        {
            const float y = 0.42f; On(Mat.Paint, Soot); foreach (int s in new[] { -1, 1 }) { Strip(V(s * 0.03f, 0.285f, 0.02f), V(s * 0.122f, 0.33f, 0.0f), 0.022f, 0.014f, 0.003f); Strip(V(s * 0.122f, 0.325f, 0f), V(s * 0.122f, y, -0.015f), 0.024f, 0.01f, 0.003f); } On(Mat.Paint, body); Panel(0f, y, 0.228f, 0.152f, 0.012f, -0.05f, 0.012f, 0.005f); Front("viewfinder", 0f, y + 0.004f, -0.0506f, 0.198f, 1.1f);
            // Its hood
            On(Mat.Cloth, Coal); m.BothSides(() => { m.Flat(P(-0.114f, y + 0.076f, -0.05f), P(0.114f, y + 0.076f, -0.05f), P(0.122f, y + 0.092f, -0.17f), P(-0.122f, y + 0.092f, -0.17f), D(Y)); foreach (int s in new[] { -1, 1 }) m.Flat(P(s * 0.114f, y - 0.076f, -0.05f), P(s * 0.114f, y + 0.076f, -0.05f), P(s * 0.122f, y + 0.092f, -0.17f), P(s * 0.122f, y - 0.02f, -0.12f), D(X * s)); }); Fine(() => { for (int k = 0; k < 5; k++) { On(Mat.Rubber, Rgb(90, 94, 100)); Turned(V(-0.08f + 0.022f * k, y - 0.0645f, -0.05f), -Z, 10, V(0.0045f, 0f), V(0.0045f, 0.003f), V(0f, 0.0035f)); } foreach (int s in new[] { -1, 1 }) { On(Mat.Rubber, Coal); Ridged(V(s * 0.127f, y, -0.015f), X * s, 0.017f, 0.014f, 14, 0.0014f); } });
            On(Mat.Paint, Coal); Block(-0.045f, y + 0.076f, -0.035f, 0.045f, y + 0.112f, 0.008f, 0.004f); m.Shining(air ? Rgb(255, 32, 24) : Rgb(70, 12, 12), air ? 1.8f : 0.8f); Block(-0.038f, y + 0.082f, 0.008f, 0.038f, y + 0.106f, 0.0115f, 0.001f); Block(-0.012f, y + 0.09f, -0.0365f, 0.012f, y + 0.1f, -0.035f, 0f); if (air) m.Halo(P(0f, y + 0.094f, 0.03f), 0.24f, Rgb(255, 40, 30), 0.4f, Shine.Steady, 0f, D(Z)); Fine(() => Rear("cam " + number, 0f, y, 0.0126f, 0.09f));
        }
        else { m.Shining(Rgb(255, 32, 24), 1.8f, Shine.Blink); m.Ball(P(0.045f, 0.236f, 0.15f), 0.009f, Few(10), Few(7)); m.Halo(P(0.045f, 0.236f, 0.165f), 0.16f, Rgb(255, 40, 30), 0.4f, Shine.Blink); }
        BigLens(mid);
    }

    /// <summary>A long lens with its rings, from the front of the camera on.</summary>
    void BigLens(float y)
    {
        void Ring(float z, params Vector2[] line) => Turned(V(0f, y, z), Z, 34, line); On(Mat.Paint, Rgb(30, 31, 35, 1.1f)); Ring(0.175f, V(0.058f, 0f), V(0.058f, 0.013f), V(0.051f, 0.016f), V(0.051f, 0.034f)); Ring(0.283f, V(0.054f, -0.002f), V(0.0555f, 0.002f), V(0.0555f, 0.05f), V(0.062f, 0.057f), V(0.062f, 0.1f), V(0.0585f, 0.103f), V(0.0585f, 0.108f), V(0.0695f, 0.114f), V(0.0695f, 0.136f)); On(Mat.Rubber, Rgb(26, 27, 30)); Ridged(V(0f, y, 0.206f), Z, 0.0545f, 0.03f, 44, 0.0014f); Ridged(V(0f, y, 0.243f), Z, 0.0575f, 0.036f, 48, 0.0014f); Ridged(V(0f, y, 0.348f), Z, 0.0655f, 0.032f, 52, 0.0014f);
        On(Mat.Paint, Rgb(24, 25, 28, 0.9f)); Ring(0.418f, V(0.07f, 0f), V(0.0835f, 0.018f), V(0.091f, 0.098f), V(0.0875f, 0.098f), V(0.08f, 0.02f), V(0.0655f, 0.01f)); On(Mat.Paint, new Vector4(0.012f, 0.010f, 0.030f, 2f)); Ring(0.424f, V(0.0655f, 0f), V(0.052f, 0.011f), V(0.032f, 0.0185f), V(0f, 0.0215f)); Fine(() =>
        {
            In(Tip(90f) * Move(0f, y, 0f), () => { Wrap("lens zoom", 0f, 0f, 0.288f, 0.312f, 0.0558f, 0.0558f, -150f, 150f, 24); Wrap("lens", 0f, 0f, 0.236f, 0.2425f, 0.0555f, 0.0555f, -120f, 120f, 20); }); On(Mat.Paint, Crimson); Ring(0.4f, V(0.0697f, 0f), V(0.0702f, 0.001f), V(0.0702f, 0.004f), V(0.0697f, 0.005f)); On(Mat.Paint, Snowy); Block(-0.0012f, y + 0.0505f, 0.196f, 0.0012f, y + 0.0518f, 0.204f);
            // The motor that zooms, beside it, with its rocker
            On(Mat.Paint, Rgb(38, 40, 45, 0.9f)); Block(0.05f, y - 0.062f, 0.2f, 0.098f, y + 0.05f, 0.34f, 0.013f); On(Mat.Rubber, Rgb(18, 18, 20)); Block(0.062f, y + 0.05f, 0.235f, 0.09f, y + 0.058f, 0.3f, 0.004f); On(Mat.Paint, Crimson); Turned(V(0.076f, y + 0.05f, 0.32f), Y, 12, V(0.007f, 0f), V(0.0065f, 0.004f), V(0f, 0.005f)); On(Mat.Rubber, Coal); Cable(0.0036f, 6, V(0.074f, y - 0.06f, 0.21f), V(0.08f, y - 0.085f, 0.18f), V(0.07f, y - 0.06f, 0.14f), V(0.074f, y - 0.03f, 0.1f)); Band(Z, 0.06f, 0.003f, false, V(0.092f, y + 0.045f, 0.27f), V(0.118f, y + 0.02f, 0.27f), V(0.124f, y - 0.02f, 0.27f), V(0.094f, y - 0.058f, 0.27f));
        });
    }

    // ---- the crane ----

}
