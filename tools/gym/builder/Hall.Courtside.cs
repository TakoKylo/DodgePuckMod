using System.Numerics;
using static Model;

/// <summary>Beside the middle line: the table where the score is kept, the chair of the umpire, sound, and opposite them the school's own television.</summary>
sealed partial class Hall
{
    /// <summary>Two tables in a row with whoever keeps the time, the score and the music. They sit at -z and look over it at the court.</summary>
    void ScorersTable()
    {
        const float hx = 1.9f, hz = 0.38f, h = 0.76f; var navy = Rgb(30, 48, 104);
        Tops(hx, hz, h); Group("score table", P(0f, 0.6f, 0f), () => { Twice(() =>
        {
            Table(hx, hz, h, navy); m.Split = 0f;
            // The school's name for whoever plays, in felt on the cloth
            string word = "DODGEBALL"; float[] wide = word.Select(c => 0.3f * art.SignAspect(c.ToString()) * 0.86f).ToArray(); float x = wide.Sum() / 2f; for (int k = 0; k < word.Length; k++) { x -= wide[k] / 2f; Painted(word[k].ToString(), P(x, 0.4f, hz + 0.036f), D(-X), D(Y), 0.3f, Rgb(248, 200, 60), 0.5f); x -= wide[k] / 2f; }
            foreach (var (cx, turn, color) in new[] { (-1.25f, 176f, Royal), (-0.1f, 187f, Royal), (1.15f, 172f, Crimson) }) In(Turn(turn) * Move(cx, 0f, -0.78f), () => { FoldingChair(Vary(SchoolBlue, (int)(cx * 10f) + 40, 3, 0.05f)); if (cx < -1f) ChairJacket(Rgb(38, 62, 128)); });
        }); Group("score things", P(0f, h, 0f), () => { var was = desk; desk = (here, h, hz); Twice(ScoreThings); desk = was; }); });
        Put_(-2.75f, 0f, 0f, 0f, () => Group("sound", P(0f, 0.7f, 0f), () => Twice(Sound)));
        Put_(2.62f, 0f, 0.15f, 0f, () => Group("loudspeaker", P(0f, 1.2f, 0f), () => Twice(() => Loudspeaker(26f))));
        Put_(-4.2f, 0f, 0.62f, 0f, () => Group("umpire", P(0f, 1.1f, 0f), () => Twice(UmpireChair)));
    }

    void ScoreThings()
    {
        const float y = 0.76f; Put_(-1.25f, y, 0.02f, 6f, () => Laptop("screen clock", Silver, "sticky a", 20f)); Put_(-0.82f, y, -0.12f, 8f, () => Mouse(Coal)); Put_(-0.12f, y, 0.04f, 0f, TimeDesk); Put_(0.52f, y, 0.06f, -8f, () => DeskMic(true)); Put_(1.24f, y, 0.04f, -7f, () => Laptop("monitor score", Rgb(60, 64, 72), null, 24f)); Put_(1.7f, y, 0.16f, 14f, Trophy);
        Fine(() =>
        {
            Put_(-0.12f, y, -0.27f, 3f, () => Papers("card score", 9, 2)); Put_(0.18f, y, -0.25f, 40f, () => Pen(Royal)); Put_(0.48f, y, -0.22f, -14f, () => Clipboard("card stats", Oak)); Put_(0.78f, y, -0.24f, 15f, () => Stopwatch(20f, Yellow)); Put_(0.84f, y, 0.0f, 60f, Whistle); Put_(-1.68f, y, 0.02f, 0f, () => PenPot(Royal)); Put_(-1.7f, y, -0.22f, 40f, () => Mug("mug badge", Navy)); Put_(0.86f, y, 0.22f, 0f, () => WaterBottle(0.6f)); Put_(-0.62f, y, 0.2f, 0f, () => WaterBottle(0.25f));
            Put_(1.62f, y, -0.2f, -8f, () => Programmes(12, 4)); Put_(-0.66f, y, -0.27f, 0f, Sweets); Put_(0.92f, y, -0.05f, 0f, () => Tape(Rgb(220, 60, 50)));
            foreach (var (x, who) in new[] { (-1.05f, "timer"), (0.2f, "umpire"), (0.93f, "play") }) Put_(x, y, 0.3f, 0f, () => NamePlate(who));
            In(Move(0.35f, 0f, 0.05f), () => PowerStrip(4)); In(Turn(-20f) * Move(1.65f, 0f, -0.62f), () => Rucksack(Rgb(120, 40, 44), 9)); In(Move(-1.82f, 0f, -0.66f), () => Bin(true, 12));
        });
    }

    /// <summary>Music for the breaks: a desk on a case, a record player nobody has replaced, headphones.</summary>
    void Sound()
    {
        In(Turn(3f), () => FlightCase(0.78f, 0.62f, 0.62f, Rgb(34, 38, 46), 3, "a-v club")); const float y = 0.762f; Put_(-0.08f, y, 0.0f, 3f, Mixer); Fine(() => { Put_(0.3f, y, 0.16f, -20f, () => HeadsetStand(Crimson)); Put_(0.3f, y, -0.14f, 12f, () => Phone("phone chat")); On(Mat.Rubber, Coal); Loops(0.55f, 0f, 0.15f, 0.16f, 0.006f, 5, 7); Cable(0.006f, 6, V(0.02f, y + 0.02f, 0.3f), V(0.06f, y - 0.06f, 0.36f), V(0.15f, 0.2f, 0.37f), V(0.4f, 0.01f, 0.32f), V(0.55f, 0.01f, 0.3f)); });
        In(Turn(-9f) * Move(-0.68f, 0f, 0.05f), () => { OpenBox(0.42f, 0.2f, 0.34f, 13); Fine(() => { for (int k = 0; k < 9; k++) { On(Mat.Paint, Vary(new[] { Royal, Crimson, Yellow, Rgb(40, 140, 80), Snowy }[k % 5], k, 3, 0.1f)); In(Tip(-9f + 2f * R(k, 4)) * Move(0f, 0.012f, -0.098f + 0.024f * k), () => Block(-0.155f, 0f, 0f, 0.155f, 0.31f, 0.004f)); } }); });
    }

    /// <summary>A loudspeaker on three legs, looking away from its user and "turn" to one side.</summary>
    void Loudspeaker(float turn)
    {
        On(Mat.Paint, Coal); Bar(V(0f, 0.32f, 0f), V(0f, 1.52f, 0f), 0.0175f, 12); Bar(V(0f, 0.3f, 0f), V(0f, 1f, 0f), 0.022f, 12); for (int k = 0; k < 3; k++) { float a = k * MathF.Tau / 3f + 0.4f; Vector3 foot = V(0.46f * MathF.Cos(a), 0.018f, 0.46f * MathF.Sin(a)); On(Mat.Paint, Coal); Bar(V(0.03f * MathF.Cos(a), 0.78f, 0.03f * MathF.Sin(a)), foot, 0.0125f, 10); Bar(V(0.03f * MathF.Cos(a), 0.36f, 0.03f * MathF.Sin(a)), Vector3.Lerp(V(0.03f * MathF.Cos(a), 0.78f, 0.03f * MathF.Sin(a)), foot, 0.62f), 0.008f, 8); On(Mat.Rubber, Coal); m.Ball(P(foot), 0.018f, 10, 6); } On(Mat.Paint, Coal); foreach (float y in new[] { 0.36f, 0.78f, 1f }) Turned(0f, y - 0.03f, 0f, 14, V(0.022f, 0f), V(0.034f, 0.004f), V(0.034f, 0.056f), V(0.022f, 0.06f));
        In(Turn(turn) * Move(0f, 1.52f, 0f), () =>
        {
            const float w = 0.2f, d = 0.19f, hi = 0.62f; On(Mat.Paint, Rgb(30, 32, 36, 0.8f)); Cut([V(-w, -d * 0.75f), V(-w * 0.62f, -d), V(w * 0.62f, -d), V(w, -d * 0.75f), V(w, d), V(-w, d)], P(0f, 0f, 0f), D(X), D(Z), D(Y), 0f, hi, 0.014f, true, true); On(Mat.Steel, Rgb(34, 36, 40, 0.7f)); In(Turn(180f), () => Panel(0f, hi / 2f, 2f * w - 0.03f, hi - 0.04f, 0.012f, -d - 0.008f, -d + 0.002f, 0.004f));
            Fine(() => { In(Turn(180f), () => { On(Mat.Rubber, Rgb(12, 12, 14)); for (int k = 0; k < 22; k++) Block(-w + 0.028f, 0.035f + k * 0.0255f, -d - 0.0085f, w - 0.028f, 0.046f + k * 0.0255f, -d - 0.008f, 0f, Side.Back); On(Mat.Steel, Alu); Panel(0f, 0.045f, 0.07f, 0.022f, 0.003f, -d - 0.011f, -d - 0.008f, 0.001f); }); On(Mat.Paint, Rgb(20, 21, 24)); Panel(0f, 0.34f, 0.22f, 0.3f, 0.008f, -d - 0.004f, -d + 0.006f, 0.002f); for (int k = 0; k < 4; k++) Knob_(-0.06f + 0.04f * k, 0.44f, -d - 0.004f); Led(0.075f, 0.44f, -d - 0.005f, -Z, 0.004f, Rgb(80, 255, 120)); On(Mat.Rubber, Coal); Cable(0.0065f, 6, V(0.03f, 0.25f, -d), V(0.03f, 0.2f, -d - 0.07f), V(0.02f, -0.1f, -d - 0.02f), V(0.03f, -0.8f, -0.03f), V(0.05f, -1.3f, -0.03f), V(-0.2f, -1.51f, -0.1f), V(-0.55f, -1.51f, 0.05f)); });
            On(Mat.Paint, Coal); foreach (int s in Two) Pipe(0.009f, 8, false, V(s * w, 0.4f, 0.05f), V(s * (w + 0.03f), 0.4f, 0.05f), V(s * (w + 0.03f), 0.4f, -0.06f), V(s * w, 0.4f, -0.06f));
        });
    }
    void Knob_(float x, float y, float z) { On(Mat.Rubber, Coal); Turned(V(x, y, z), -Z, 12, V(0.011f, 0f), V(0.0095f, 0.012f), V(0f, 0.013f)); On(Mat.Paint, White); Block(x - 0.0008f, y, z - 0.0136f, x + 0.0008f, y + 0.009f, z - 0.0128f); }

    /// <summary>A seat high enough to see over the net: steps at the back, padded where players run into it.</summary>
    void UmpireChair()
    {
        const float high = 1.42f, w = 0.3f; var blue = Rgb(40, 84, 168, 1.1f); On(Mat.Paint, Rgb(220, 222, 224, 1.1f)); foreach (int s in Two) { Bar(V(s * (w + 0.12f), 0.02f, 0.34f), V(s * w, high + 0.32f, 0.26f), 0.021f, 12); Bar(V(s * (w + 0.1f), 0.02f, -0.52f), V(s * w, high, -0.12f), 0.021f, 12); Pipe(0.018f, 10, false, V(s * w, high, -0.12f), V(s * w, high + 0.6f, -0.2f), V(s * w, high + 0.64f, -0.17f), V(s * w, high + 0.34f, 0.25f)); Bar(V(s * (w + 0.09f), 0.32f, 0.33f), V(s * (w + 0.085f), 0.32f, -0.4f), 0.015f, 10); foreach (float z in new[] { 0.34f, -0.52f }) { On(Mat.Rubber, Coal); Turned(s * (w + (z > 0f ? 0.12f : 0.1f)), 0f, z, 12, V(0.03f, 0f), V(0.03f, 0.03f), V(0.021f, 0.05f)); On(Mat.Paint, Rgb(220, 222, 224, 1.1f)); } }
        for (int k = 1; k < 5; k++) { float y = k * high / 5f, t = y / high, z = -0.52f + 0.4f * t, x = w + 0.1f * (1f - t); On(Mat.Paint, Rgb(220, 222, 224, 1.1f)); Block(-x, y - 0.012f, z - 0.045f, x, y + 0.012f, z + 0.045f, 0.003f); float yy = y, zz = z, xx = x; Fine(() => { On(Mat.Rubber, Rgb(40, 42, 46)); for (int j = 0; j < 4; j++) Block(-xx + 0.03f, yy + 0.012f, zz - 0.033f + 0.018f * j, xx - 0.03f, yy + 0.0136f, zz - 0.024f + 0.018f * j, 0f, Side.All & ~Side.Bottom); }); }
        On(Mat.Paint, Rgb(180, 184, 188)); Plate(0f, 0.08f, 2f * w + 0.03f, 0.4f, 0.02f, high - 0.024f, high, 0.003f); On(Mat.Vinyl, blue); Plate(0f, 0.04f, 2f * w - 0.06f, 0.34f, 0.05f, high, high + 0.055f, 0.022f); In(Tip(7f) * Move(0f, high + 0.38f, -0.185f), () => Panel(0f, 0f, 2f * w - 0.032f, 0.24f, 0.05f, -0.022f, 0.022f, 0.02f));
        // Padding at the front, with the school's duck on it
        On(Mat.Vinyl, blue); In(Tip(-3.2f) * Move(0f, 0.62f, 0.35f), () => { Panel(0f, 0f, 0.82f, 0.94f, 0.05f, -0.035f, 0.035f, 0.028f); In(Turn(180f), () => Coin("bibs", V(0f, 0.08f, -0.0362f), X, Y, 0.17f, null, 30)); });
        Fine(() => { In(Move(0.12f, high + 0.056f, 0.03f), () => Clipboard("card score", Royal)); In(Move(-w - 0.03f, high + 0.42f, 0.14f), () => { On(Mat.Paint, Yellow); Panel(0f, 0f, 0.075f, 0.105f, 0.006f, -0.001f, 0.001f); On(Mat.Paint, Crimson); In(Roll(14f) * Move(0.01f, 0.01f, 0.003f), () => Panel(0f, 0f, 0.075f, 0.105f, 0.006f, -0.001f, 0.001f)); }); In(Turn(20f) * Move(0.46f, 0f, -0.3f), () => WaterBottle(0.5f)); On(Mat.Cloth, Rgb(200, 40, 40)); Pipe(0.003f, 5, false, Smooth(5, V(w, high + 0.5f, 0.04f), V(w + 0.01f, high + 0.3f, 0.05f), V(w + 0.02f, high + 0.24f, 0.06f), V(w + 0.022f, high + 0.3f, 0.07f), V(w, high + 0.5f, 0.055f))); In(Tip(90f) * Move(w + 0.02f, high + 0.225f, 0.06f), Whistle); });
    }

    // ---- the A-V club ----

    /// <summary>A camera that follows the ball, a case full of its things, and somebody's chair. Its user looks to +z, at the court.</summary>
    void CameraPlace()
    {
        Group("camera", P(0f, 1.2f, 0f), () => Twice(() => In(Turn(-4f), () => { Tripod(1.22f); In(Move(0f, 1.42f, 0f), () => { FluidHead(); In(Tip(5f), () => Tilted(1)); }); })));
        Put_(-1.35f, 0f, -0.35f, 0f, () => Group("camera case", P(0f, 0.6f, 0f), () => Twice(() =>
        {
            In(Turn(9f), () => FlightCase(0.9f, 0.56f, 0.56f, Rgb(30, 52, 110), 8, "camera")); const float y = 0.702f; Put_(-0.12f, y, 0.02f, 12f, () => Monitor("monitor multi", 0.46f, "sticky b", 4f, 0.09f)); Fine(() => { Put_(0.32f, y, -0.1f, -24f, () => PhotoCamera()); Put_(0.1f, y, -0.2f, 20f, () => HeadsetLying(Coal)); Put_(-0.36f, y, -0.14f, 0f, () => PaperCup(true)); });
        })));
        Put_(1.25f, 0f, -0.6f, 0f, () => Group("camera chair", P(0f, 0.5f, 0f), () => Twice(() =>
        {
            In(Turn(196f), () => { FoldingChair(Rgb(40, 42, 48)); ChairJacket(Rgb(30, 92, 84)); }); Fine(() => { In(Turn(30f) * Move(0.64f, 0f, 0.1f), Satchel); In(Turn(-60f) * Move(0.45f, 0f, -0.42f), () => HandMic(false)); On(Mat.Rubber, Coal); Loops(-0.55f, 0f, 0.3f, 0.24f, 0.0075f, 6, 11); Cable(0.0075f, 7, V(-0.55f, 0.01f, 0.54f), V(-0.9f, 0.01f, 0.7f), V(-1.2f, 0.012f, 0.35f), V(-1.25f, 0.05f, 0.45f)); In(Move(0.42f, 0f, 0.55f), () => Tape(Rgb(36, 36, 40))); });
        })));
        // A lamp for interviews that never stops anybody
        Put_(2.35f, 0f, 0.1f, 0f, () => Group("light stand", P(0f, 1.2f, 0f), () => Twice(LightStand)));
    }

    /// <summary>A soft light on a stand; it looks up to the side.</summary>
    void LightStand()
    {
        On(Mat.Steel, Rgb(60, 62, 68)); Bar(V(0f, 0.18f, 0f), V(0f, 1.92f, 0f), 0.012f, 10); // One leg under the lamp
        for (int k = 0; k < 3; k++) { float a = k * MathF.Tau / 3f + 4.014f; Bar(V(0f, 0.52f, 0f), V(0.42f * MathF.Cos(a), 0.0055f, 0.42f * MathF.Sin(a)), 0.009f, 8); Bar(V(0f, 0.2f, 0f), V(0.22f * MathF.Cos(a), 0.262f, 0.22f * MathF.Sin(a)), 0.006f, 6); } foreach (float y in new[] { 0.52f, 1.05f, 1.5f }) { On(Mat.Paint, Coal); Turned(0f, y - 0.03f, 0f, 12, V(0.012f, 0f), V(0.022f, 0.004f), V(0.022f, 0.056f), V(0.012f, 0.06f)); }
        In(Turn(-140f) * Move(0f, 1.95f, 0f), () => In(Tip(-12f), () =>
        {
            On(Mat.Paint, Coal); Block(-0.06f, -0.06f, -0.12f, 0.06f, 0.06f, 0.08f, 0.012f); On(Mat.Cloth, Rgb(22, 23, 26)); foreach (int s in Two) { m.BothSides(() => m.Flat(P(s * 0.06f, -0.06f, 0.08f), P(s * 0.06f, 0.06f, 0.08f), P(s * 0.32f, 0.24f, 0.36f), P(s * 0.32f, -0.24f, 0.36f), D(V(s, 0f, -0.9f)))); m.BothSides(() => m.Flat(P(-0.06f, s * 0.06f, 0.08f), P(0.06f, s * 0.06f, 0.08f), P(0.32f, s * 0.24f, 0.36f), P(-0.32f, s * 0.24f, 0.36f), D(V(0f, s, -0.7f)))); }
            m.Shining(Rgb(255, 244, 224), 1.5f); Block(-0.315f, -0.235f, 0.345f, 0.315f, 0.235f, 0.349f, 0f, Side.Front); On(Mat.Cloth, Rgb(22, 23, 26)); foreach (int s in Two) { Block(s * 0.32f - 0.008f, -0.245f, 0.34f, s * 0.32f + 0.008f, 0.245f, 0.372f, 0.002f); Block(-0.32f, s * 0.24f - 0.008f, 0.34f, 0.32f, s * 0.24f + 0.008f, 0.372f, 0.002f); }
            Light(Lamp.Panel(zone, P(0f, 0f, 0.37f), D(X) * 0.3f, D(Y) * 0.22f, L(Rgb(255, 240, 214), 5f)));
        }));
        Fine(() => { On(Mat.Rubber, Coal); Cable(0.0055f, 6, V(0.02f, 1.9f, 0.02f), V(0.03f, 1.5f, 0.03f), V(0.02f, 0.9f, 0.02f), V(0.05f, 0.3f, 0.03f), V(-0.1f, 0.01f, -0.1f), V(-0.5f, 0.01f, -0.3f)); });
    }
}
